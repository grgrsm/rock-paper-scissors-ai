using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using MoveGame.Models;

namespace MoveGame.Services;

// HMAC-SHA256 keys
public class HmacService
{
    private readonly IDataProtector _protector;

    public HmacService(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("MoveGame.Round.v1");
    }

    public StartResponse StartRound(List<string> moves)
    {
        int moveIndex = RandomNumberGenerator.GetInt32(moves.Count);
        byte[] keyBytes = RandomNumberGenerator.GetBytes(32);

        RoundSecret secret = new RoundSecret();
        secret.ComputerMove = moves[moveIndex];
        secret.KeyHex = Convert.ToHexString(keyBytes).ToLowerInvariant();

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
            string json = _protector.Unprotect(token);
            return JsonSerializer.Deserialize<RoundSecret>(json);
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
        byte[] hash = HMACSHA256.HashData(key, data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
