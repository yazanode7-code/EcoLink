namespace EcoLink.Services;

public class ServiceResult
{
    public bool Succeeded { get; private set; }
    public string? Error { get; private set; }

    private ServiceResult() { }

    public static ServiceResult Success()
        => new ServiceResult { Succeeded = true };

    public static ServiceResult Fail(string error)
        => new ServiceResult { Succeeded = false, Error = error };
}
