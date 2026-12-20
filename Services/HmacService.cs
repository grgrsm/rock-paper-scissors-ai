using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using MoveGame.Models;

namespace MoveGame.Services;

// HMAC-SHA256 keys
public class HmacService
{
    private const string ProtectorPurpose = "MoveGame.Round.v1";

    private readonly IDataProtector _protector;
    private readonly AppSettings _settings;

    public HmacService(IDataProtectionProvider provider, AppSettings settings)
    {
        _protector = provider.CreateProtector(ProtectorPurpose);
        _settings = settings;
    }

    public StartResponse StartRound(List<string> moves)
    {
        RoundSecret secret = CreateSecret(moves);

        StartResponse response = new StartResponse();
        response.Commitment = ComputeHmac(secret.KeyHex, secret.ComputerMove);
        response.Token = _protector.Protect(JsonSerializer.Serialize(secret));
        return response;
    }

    public RoundSecret OpenToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RoundSecret>(_protector.Unprotect(token));
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string ComputeHmac(string keyHex, string message)
    {
        byte[] key = Convert.FromHexString(keyHex);
        byte[] data = Encoding.UTF8.GetBytes(message);
        return Convert.ToHexString(HMACSHA256.HashData(key, data)).ToLowerInvariant();
    }

    private RoundSecret CreateSecret(List<string> moves)
    {
        RoundSecret secret = new RoundSecret();
        secret.ComputerMove = moves[RandomNumberGenerator.GetInt32(moves.Count)];
        secret.KeyHex = Convert.ToHexString(RandomNumberGenerator.GetBytes(_settings.KeyBytes)).ToLowerInvariant();
        return secret;
    }
}
