using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CampRegistration.Models;

namespace CampRegistration.Data;

public static class SessionEditVersion
{
    // The snapshot represents the editable values when the form was opened.
    // Checking it under the session write lock avoids a schema migration.
    public static string Get(CampSession session)
    {
        var snapshot = FormattableString.Invariant($"{session.SessionId}:{session.ActivityDate.Ticks}:{session.RegistrationStart.Ticks}:{session.RegistrationEnd.Ticks}:{session.Capacity}:{session.IsCancelled}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot)));
    }
}
