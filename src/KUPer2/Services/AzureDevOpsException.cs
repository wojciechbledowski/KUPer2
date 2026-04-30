namespace KUPer2.Services;

/// <summary>
/// Thrown when the Azure DevOps REST API returns an error response.
/// Carries the HTTP status code so callers can present a specific message.
/// </summary>
public sealed class AzureDevOpsException : Exception
{
    public int StatusCode { get; }

    public AzureDevOpsException(int statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>Builds a user-friendly message from an HTTP status code.</summary>
    public static AzureDevOpsException FromStatusCode(int code, string url)
    {
        var detail = code switch
        {
            401 => "Authentication failed — check your Personal Access Token (PAT) in Settings.",
            403 => "Access denied — your PAT may lack the required 'Code (Read)' scope.",
            404 => $"Resource not found — verify the organization, project, and repository names.\n({url})",
            429 => "Azure DevOps rate limit hit — please wait a moment and try again.",
            >= 500 => $"Azure DevOps server error ({code}) — the service may be temporarily unavailable.",
            _ => $"Unexpected HTTP {code} from Azure DevOps.\n({url})"
        };

        return new AzureDevOpsException(code, detail);
    }
}
