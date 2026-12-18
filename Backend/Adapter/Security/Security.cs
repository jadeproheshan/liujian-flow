using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Cryptography;
namespace Flow;

public class Passwords : IPasswordHasher
{
    readonly PasswordHasher<string> hasher = new();
    public string Hash(string password) => hasher.HashPassword("", password);
    public bool Matches(string hash, string password) => hasher.VerifyHashedPassword("", hash, password) != PasswordVerificationResult.Failed;
}
public class MemorySessions : ISessionStore
{
    readonly ConcurrentDictionary<string, (int Id, DateTime Until)> sessions = new();
    public string Start(int id)
    {
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        sessions[token] = (id, DateTime.UtcNow.AddHours(8));
        return token;
    }
    public int? Find(string? token) => token != null && sessions.TryGetValue(token, out var item) && item.Until > DateTime.UtcNow ? item.Id : null;
    public void End(string token) => sessions.TryRemove(token, out _);
    public void Invalidate(int id)
    {
        foreach (var entry in sessions.Where(item => item.Value.Id == id)) End(entry.Key);
    }
}
