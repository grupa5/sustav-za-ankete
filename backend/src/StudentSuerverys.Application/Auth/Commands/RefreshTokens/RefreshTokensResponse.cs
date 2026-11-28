using StudentSuerverys.Application.Auth.Common;

namespace StudentSuerverys.Application.Auth.Commands.RefreshTokens;

public sealed record RefreshTokensResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    string TokenType = "Bearer")
{
    public static RefreshTokensResponse From(IssuedTokens tokens) => new(
        tokens.AccessToken,
        tokens.AccessTokenExpiresAt,
        tokens.RefreshToken,
        tokens.RefreshTokenExpiresAt);
}
