using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace API.Services;

/// <summary>
/// Signs the tokens people sign in with, so whoever knows it can sign in as anybody. It never belongs in the repository.
/// Comes from the TRAINALGS_TOKEN_KEY environment variable, otherwise from a file made on the first start.
/// </summary>
public class TokenKey
{
    private const int Length = 64; // HMAC-SHA512 needs at least that many bytes

    public SymmetricSecurityKey Key { get; }

    public TokenKey(IHostEnvironment environment)
    {
        var variable = Environment.GetEnvironmentVariable("TRAINALGS_TOKEN_KEY");
        var key = string.IsNullOrEmpty(variable) ? FromFile(Path.Combine(environment.ContentRootPath, "token.key")) : Encoding.UTF8.GetBytes(variable);
        if (key.Length < Length) throw new InvalidOperationException($"The token key needs at least {Length} bytes");
        Key = new SymmetricSecurityKey(key);
    }

    private static byte[] FromFile(string path)
    {
        if (!File.Exists(path))
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using var file = new FileStream(path, options);
            file.Write(RandomNumberGenerator.GetBytes(Length));
        }
        return File.ReadAllBytes(path);
    }
}
