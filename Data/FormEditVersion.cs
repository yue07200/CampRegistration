using System.Security.Cryptography;
using System.Text.Json;
using CampRegistration.Models;

namespace CampRegistration.Data;

public static class FormEditVersion
{
    private static string Hash(object snapshot) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(snapshot)));

    public static string Profile(AppUser user) =>
        Hash(new { user.UserId, user.Name, user.Phone });

    public static string Registration(Registration record) =>
        Hash(new { record.RegistrationId, record.ContactName, record.ContactPhone, record.ContactEmail });
}
