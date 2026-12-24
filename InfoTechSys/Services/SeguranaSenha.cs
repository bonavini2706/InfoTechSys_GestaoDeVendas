
using System.Security.Cryptography;

namespace InfoTechSys.Services;

public static class SegurancaSenha
{
    private const int Iteracoes = 120000;
    private const int TamanhoSalt = 16;
    private const int TamanhoHash = 32;

    public static (string Hash, string Salt) CriarHash(string senha)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(TamanhoSalt);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            senha,
            salt,
            Iteracoes,
            HashAlgorithmName.SHA256,
            TamanhoHash);

        return (
            Convert.ToBase64String(hash),
            Convert.ToBase64String(salt));
    }

    public static bool VerificarSenha(
        string senha,
        string hashArmazenado,
        string saltArmazenado)
    {
        try
        {
            byte[] salt = Convert.FromBase64String(saltArmazenado);
            byte[] hashEsperado = Convert.FromBase64String(hashArmazenado);

            byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                senha,
                salt,
                Iteracoes,
                HashAlgorithmName.SHA256,
                hashEsperado.Length);

            return CryptographicOperations.FixedTimeEquals(
                hashCalculado,
                hashEsperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
