namespace NftApi.Services
{
    public interface IApiKeyService
    {
        bool IsValidApiKey(string apiKey);
    }
}
