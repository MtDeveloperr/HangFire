using Hangfire;
using JobScheduler.Api.Domain;
using System.Text;

namespace JobScheduler.Api.Service
{
    public class HttpJobRunner(HttpClient http)
    {
        private readonly HttpClient _http = http;

        [AutomaticRetry(Attempts = 3)]
        public async Task ExecuteAsync(HttpJob job, CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(new HttpMethod(job.Method), job.Url)
            {
                Content = job.Body is null ? null : new StringContent(job.Body, Encoding.UTF8, "application/json")
            };
            if (job.Headers != null)
                foreach (var (k, v) in job.Headers) req.Headers.TryAddWithoutValidation(k, v);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(job.TimeoutSeconds));

            var resp = await _http.SendAsync(req, cts.Token);
            resp.EnsureSuccessStatusCode(); // başarısızsa retry devreye girer
        }
    }
}