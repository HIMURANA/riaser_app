using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using ProBix.Entity;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace ProBix.Service
{

    public class KeyManagementService
    {
        private readonly RSA _rsa;
        private readonly string _kid;
        private const string KeyFilePath = "rsa_key.xml"; // Path to store the RSA key

        public KeyManagementService()
        {
            _rsa = LoadOrCreateRsaKey();
            _kid = "a74e1f84-2b79-4d5e-9d7a-3e7f8b81c92b"; // Fixed key ID
        }

        private RSA LoadOrCreateRsaKey()
        {
            RSA rsa = RSA.Create(2048);

            if (File.Exists(KeyFilePath))
            {
                var keyXml = File.ReadAllText(KeyFilePath);
                rsa.FromXmlString(keyXml); // Load the existing RSA key from file
            }
            else
            {
                rsa = RSA.Create(2048); // Create a new 2048-bit RSA key
                var keyXml = rsa.ToXmlString(true);
                File.WriteAllText(KeyFilePath, keyXml); // Save the new key to file
            }

            return rsa;
        }

        public string GenerateJwtToken(string userId, string audience, string issuer, string? userRoleId = "")
        {
            var securityKey = new RsaSecurityKey(_rsa);
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                new Claim(JwtRegisteredClaimNames.Iss, issuer),
                new Claim(JwtRegisteredClaimNames.Aud, audience),
                new Claim(JwtRegisteredClaimNames.Exp, DateTimeOffset.UtcNow.AddDays(60).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
            }),
                Expires = DateTime.UtcNow.AddDays(60),
                SigningCredentials = credentials
            };

            if (!string.IsNullOrEmpty(userRoleId)) tokenDescriptor.Subject.AddClaim(new Claim("user_role_id", userRoleId));

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateJwtSecurityToken(tokenDescriptor);

            token.Header.Remove("typ");
            token.Header.Add("kid", _kid);

            return tokenHandler.WriteToken(token);
        }

        /// Short-lived token for the read-only HR demo. Carries `demo=1` and `demo_req=<DemoRequest.Id>`;
        /// DemoGuardMiddleware keys off these claims to block writes, mask data and honour revocation.
        public string GenerateDemoJwtToken(string userId, string audience, string issuer, string userRoleId, int demoRequestId, TimeSpan lifetime)
        {
            var securityKey = new RsaSecurityKey(_rsa);
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);
            var expires = DateTime.UtcNow.Add(lifetime);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, userId),
                    new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                    new Claim(JwtRegisteredClaimNames.Iss, issuer),
                    new Claim(JwtRegisteredClaimNames.Aud, audience),
                    new Claim("user_role_id", userRoleId),
                    new Claim("demo", "1"),
                    new Claim("demo_req", demoRequestId.ToString())
                }),
                Expires = expires,
                SigningCredentials = credentials
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateJwtSecurityToken(tokenDescriptor);
            token.Header.Remove("typ");
            token.Header.Add("kid", _kid);
            return tokenHandler.WriteToken(token);
        }

        public string GetJwksJson()
        {
            var publicKeyParameters = _rsa.ExportParameters(false);
            var jwk = new
            {
                kty = "RSA",
                kid = _kid,
                alg = "RS256",
                use = "sig",
                n = Base64UrlEncoder.Encode(publicKeyParameters.Modulus),
                e = Base64UrlEncoder.Encode(publicKeyParameters.Exponent)
            };

            var jwks = new
            {
                keys = new[] { jwk }
            };

            return JsonSerializer.Serialize(jwks);
        }

        public string GenerateVerifyToken(string phoneNumber, string issuer, string audience)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var securityKey = new RsaSecurityKey(_rsa);
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new Claim[]
                {
                new Claim(ClaimTypes.Name, phoneNumber),
                }),
                Expires = DateTime.UtcNow.AddDays(5),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = credentials
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public RSA Rsa => _rsa;
        public string Kid => _kid;

        /// <summary>
        /// Validates a verify token and returns the phone number claim. Returns null if invalid or expired.
        /// </summary>
        public string? ValidateVerifyToken(string token, string issuer, string audience)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var securityKey = new RsaSecurityKey(_rsa);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = securityKey,
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
                return principal.Identity?.Name;
            }
            catch
            {
                return null;
            }
        }
    }
}
