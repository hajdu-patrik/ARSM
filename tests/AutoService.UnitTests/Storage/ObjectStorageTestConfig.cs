using Microsoft.Extensions.Configuration;

namespace AutoService.UnitTests.Storage;

/** Settings fixtures for the object-storage tests, and the process variables that must be cleared around them. */
internal static class ObjectStorageTestConfig
{
    public static readonly string[] Keys =
    [
        "Provider", "ServiceUrl", "Region", "BucketName", "AccessKeyId", "SecretAccessKey",
        "ForcePathStyle", "AutoCreateBucket", "DisablePayloadSigning", "DisableDefaultChecksumValidation"
    ];

    public static readonly string[] VariableNames = Keys.Select(key => $"ObjectStorage__{key}").ToArray();

    public static Dictionary<string, string?> S3Values() => new()
    {
        ["ObjectStorage:ServiceUrl"] = "http://localhost:9000",
        ["ObjectStorage:Region"] = "us-east-1",
        ["ObjectStorage:BucketName"] = "unit-test-bucket",
        ["ObjectStorage:AccessKeyId"] = "unit-test-access",
        ["ObjectStorage:SecretAccessKey"] = "unit-test-not-a-secret",
        ["ObjectStorage:ForcePathStyle"] = "true",
        ["ObjectStorage:AutoCreateBucket"] = "false",
        ["ObjectStorage:DisablePayloadSigning"] = "true",
        ["ObjectStorage:DisableDefaultChecksumValidation"] = "false",
    };

    public static IConfiguration Build(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
