namespace Maestranza.Compartido.Comun;

public sealed class ResultadoServicio<T>
{
    public bool Success { get; }
    public string? Error { get; }
    public T? Data { get; }

    private ResultadoServicio(bool success, T? data, string? error)
    {
        Success = success;
        Data = data;
        Error = error;
    }

    public static ResultadoServicio<T> Ok(T data) => new(true, data, null);
    public static ResultadoServicio<T> Fail(string error) => new(false, default, error);
}
