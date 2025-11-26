namespace NftApi.Services
{
    public class ApiKeyService : IApiKeyService
    {
        private readonly List<string> _validApiKeys;

        public ApiKeyService(IConfiguration configuration)
        {
            _validApiKeys = configuration.GetSection("ApiKey:ValidKeys")
                .Get<List<string>>() ?? new List<string>();
        }

        public bool IsValidApiKey(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                return false;

            return _validApiKeys.Contains(apiKey);
        }
    }
}