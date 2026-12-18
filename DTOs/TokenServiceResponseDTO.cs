namespace abibas_back.DTOs
{
    public class TokenServiceResponseDTO
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime expTime { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
