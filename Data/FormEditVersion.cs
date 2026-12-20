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

    // Capacity and other members' bookings do not change the activity the member agreed to.
    public static string RegistrationOffer(CampSession session) =>
        Hash(new
        {
            session.SessionId, session.CampId, session.ActivityDate,
            session.RegistrationStart, session.RegistrationEnd, session.IsCancelled,
            session.Camp.Name, session.Camp.Location, session.Camp.Description, session.Camp.IsPublished
        });

    public static string RegistrationReview(Registration record) =>
        Hash(new
        {
            ContactVersion = Registration(record),
            OfferVersion = RegistrationOffer(record.Session),
            record.Status, record.UserId, record.RegisteredAt,
            record.User.Name, record.User.Email
        });
}
