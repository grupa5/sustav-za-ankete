namespace StudentSuerverys.Application.Auth.Common;

public sealed record IssuedTokens(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);
