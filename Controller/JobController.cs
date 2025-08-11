using Hangfire;
using JobScheduler.Api.Domain;
using JobScheduler.Api.Service;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;

namespace JobScheduler.Api.Controller
{
    [ApiController]
    [Route("api/jobs")]
    public class JobController : ControllerBase
    {
        private readonly IBackgroundJobClient _jobs;
        private readonly HttpJobRunner _runner;
        
        // Çalışan periyodik işlerin açık/kapalı durumu
        private static readonly ConcurrentDictionary<string, bool> Enabled = new();

        public JobController(IBackgroundJobClient jobs, HttpJobRunner runner)
        {
            _jobs = jobs;
            _runner = runner;
        }

        /// <summary>
        /// Verilen HTTP işini (URL/Method/Header/Body) anında Hangfire kuyruğuna ekler (fire-and-forget).
        /// </summary>
        /// <param name="job">Gönderilecek HTTP isteğinin detayları.</param>
        /// <returns>200 OK: İş kuyruğa eklendi.</returns>
        /// <example>
        /// POST /api/jobs/http/enqueue
        /// {
        ///   "url": "https://example.com/hook",
        ///   "method": "POST",
        ///   "body": "{\"x\":1}"
        /// }
        /// </example>
        [HttpPost("http/enqueue")]
        public IActionResult EnqueueHttp([FromBody] HttpJob job)
        {
            _jobs.Enqueue(() => _runner.ExecuteAsync(job, CancellationToken.None));
            return Ok("Enqueued");
        }

        /// <summary>
        /// Verilen anahtar adıyla periyodik bir HTTP işini başlatır.
        /// İş her çalışmasının sonunda <paramref name="seconds"/> saniye sonrasına kendini yeniden planlar.
        /// </summary>
        /// <param name="key">İşi benzersiz tanımlayan anahtar (örn: "hello15").</param>
        /// <param name="seconds">Çalışma aralığı (saniye).</param>
        /// <param name="job">Gönderilecek HTTP isteğinin detayları.</param>
        /// <returns>200 OK: Başlatıldı ya da zaten çalışıyor bilgisi.</returns>
        /// <example>
        /// POST /api/jobs/http/loop/start?key=hello15&amp;seconds=15
        /// {
        ///   "url": "https://example.com/hook",
        ///   "method": "POST",
        ///   "body": "{\"message\":\"Merhaba dünya\"}"
        /// }
        /// </example>
        [HttpPost("http/loop/start")]
        public IActionResult StartLoop([FromQuery] string key, [FromQuery] int seconds, [FromBody] HttpJob job)
        {
            if (Enabled.TryGetValue(key, out var on) && on) return Ok("Already running");
            Enabled[key] = true;

            _jobs.Enqueue<JobController>(c => c.RunOnce(key, seconds, job));
            return Ok("Started");
        }

        /// <summary>
        /// Verilen anahtar adına sahip periyodik HTTP işini durdurur.
        /// </summary>
        /// <param name="key">Durdurulacak işin anahtarı.</param>
        /// <returns>200 OK: Durduruldu.</returns>
        [HttpPost("http/loop/stop")]
        public IActionResult StopLoop([FromQuery] string key)
        {
            Enabled[key] = false;
            return Ok("Stopped");
        }

        /// <summary>
        /// Periyodik HTTP işinin tek seferlik çalışmasıdır; işi yürütür ve devam ediyorsa kendini yeniden planlar.
        /// </summary>
        /// <remarks>
        /// Doğrudan dışarıdan çağrılmamalıdır; Hangfire tarafından tetiklenir.
        /// Hata durumunda otomatik yeniden deneme kapalıdır.
        /// </remarks>
        /// <param name="key">İş anahtarı.</param>
        /// <param name="seconds">Bir sonraki çalışmaya kadar beklenecek saniye.</param>
        /// <param name="job">HTTP iş detayları.</param>
        [NonAction] // <<< BU ÖNEMLİ
        [ApiExplorerSettings(IgnoreApi = true)] // Swagger'da gizle
        [AutomaticRetry(Attempts = 0)]
        public async Task RunOnce(string key, int seconds, HttpJob job)
        {
            await _runner.ExecuteAsync(job, CancellationToken.None);

            if (Enabled.TryGetValue(key, out var on) && on)
            {
                BackgroundJob.Schedule<JobController>(
                    c => c.RunOnce(key, seconds, job),
                    TimeSpan.FromSeconds(seconds));
            }
        }

    }
}