namespace abibas_back.Services.Classes
{
    /// <summary>
    /// Обертка для возврата бизнес-ошибок из сервиса. Паттерн "Result"
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Result<T>
    {
        public bool IsSuccess {  get; }
        public T? Value { get; }
        public string? Error { get; }
        public int? StatusCode { get; }

        private Result(bool ok, T? val, string? err, int? statusCode)
        {
            IsSuccess = ok; Value = val; Error = err; StatusCode = statusCode;
        }

        // фабрика
        public static Result<T> Ok(T value) => new(true, value, null, 200);
        public static Result<T> Fail(string err, int statusCode = 400) => new(false, default, err, statusCode);
    }
}
