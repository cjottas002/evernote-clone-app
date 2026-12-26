using System;

namespace EvernoteClone.Services.Firebase;

public record UserSession(string UserId, string IdToken, string RefreshToken, DateTimeOffset ExpiresAt);
