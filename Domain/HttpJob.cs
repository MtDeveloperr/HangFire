namespace JobScheduler.Api.Domain
{
    public record HttpJob(
     string Url,
     string Method = "POST",
     Dictionary<string, string>? Headers = null,
     string? Body = null,
     int TimeoutSeconds = 30);
}
