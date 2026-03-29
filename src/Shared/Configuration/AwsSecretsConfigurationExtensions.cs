using System.Text.Json;
using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Configuration;

namespace Shared.Configuration;

public static class AwsSecretsConfigurationExtensions
{
    public static async Task<bool> AddAwsSecretsIfConfiguredAsync(this ConfigurationManager configuration)
    {
        var enabled = configuration.GetValue<bool?>("SecretsManager:Enabled") ?? false;
        var secretName = configuration["SecretsManager:SecretName"];

        if (!enabled || string.IsNullOrWhiteSpace(secretName))
            return false;

        var regionName = configuration["AWS_REGION"] ?? "us-east-1";
        using var client = new AmazonSecretsManagerClient(RegionEndpoint.GetBySystemName(regionName));

        var response = await client.GetSecretValueAsync(new GetSecretValueRequest
        {
            SecretId = secretName
        });

        if (string.IsNullOrWhiteSpace(response.SecretString))
            return false;

        var values = JsonSerializer.Deserialize<Dictionary<string, string>>(response.SecretString);
        if (values is null || values.Count == 0)
            return false;

        var normalizedValues = values.ToDictionary(
            pair => pair.Key.Replace("__", ":"),
            pair => pair.Value);

        configuration.AddInMemoryCollection(normalizedValues);
        return true;
    }
}
