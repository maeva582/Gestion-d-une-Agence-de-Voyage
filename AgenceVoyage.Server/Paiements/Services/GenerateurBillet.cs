using System.Security.Cryptography;
using System.Text;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Crée les billets : un numéro lisible et un texte de QR code signé.
/// Le QR code contient : version | numéro | départ | signature.
/// La signature (HMAC-SHA256 avec une clé secrète du serveur) empêche de fabriquer
/// un faux billet : sans la clé, impossible de produire une signature valide.
/// </summary>
public class GenerateurBillet
{
	public const string Prefixe = "HV";
	public const string VersionQr = "HV1";
	public const int LongueurSuffixe = 4;
	public const int LongueurSignature = 16;

	// Sans 0, O, 1 et I pour éviter les confusions quand le numéro est saisi à la main.
	private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

	private readonly byte[] _cle;

	/// <param name="cleSecrete">Clé du serveur (à mettre dans la configuration, jamais dans Git).</param>
	public GenerateurBillet(string cleSecrete)
	{
		if (string.IsNullOrWhiteSpace(cleSecrete) || cleSecrete.Length < 16)
			throw new ArgumentException("La clé secrète doit contenir au moins 16 caractères.", nameof(cleSecrete));

		_cle = Encoding.UTF8.GetBytes(cleSecrete);
	}

	public BilletDto Generer(DemandeBilletDto demande)
	{
		ArgumentNullException.ThrowIfNull(demande);

		if (string.IsNullOrWhiteSpace(demande.NomPassager))
			throw new ArgumentException("Le nom du passager est obligatoire.", nameof(demande));
		if (demande.DepartId == Guid.Empty)
			throw new ArgumentException("Le départ est obligatoire.", nameof(demande));

		string numero = NouveauNumero(demande.DateDepart);

		return new BilletDto
		{
			Numero = numero,
			CodeQr = CreerCodeQr(numero, demande.DepartId),
			ReferenceReservation = demande.ReferenceReservation,
			NomPassager = demande.NomPassager.Trim(),
			DepartId = demande.DepartId,
			DateDepart = demande.DateDepart,
			Trajet = demande.Trajet,
			NumeroSiege = demande.NumeroSiege,
			Statut = StatutBillet.Valide
		};
	}

	/// <summary>
	/// Lit le texte d'un QR code. Renvoie faux si le format est mauvais
	/// ou si la signature ne correspond pas (billet falsifié ou modifié).
	/// </summary>
	public bool LireCodeQr(string? codeQr, out string numero, out Guid departId)
	{
		numero = string.Empty;
		departId = Guid.Empty;

		if (string.IsNullOrWhiteSpace(codeQr))
			return false;

		var morceaux = codeQr.Trim().Split('|');
		if (morceaux.Length != 4 || morceaux[0] != VersionQr)
			return false;

		if (!Guid.TryParseExact(morceaux[2], "N", out var depart))
			return false;

		string attendue = Signer(morceaux[1], depart);
		bool signatureOk = CryptographicOperations.FixedTimeEquals(
			Encoding.ASCII.GetBytes(attendue),
			Encoding.ASCII.GetBytes(morceaux[3]));

		if (!signatureOk)
			return false;

		numero = morceaux[1];
		departId = depart;
		return true;
	}

	private string CreerCodeQr(string numero, Guid departId) =>
		$"{VersionQr}|{numero}|{departId:N}|{Signer(numero, departId)}";

	private string Signer(string numero, Guid departId)
	{
		byte[] donnees = Encoding.UTF8.GetBytes($"{numero}|{departId:N}");
		byte[] hash = HMACSHA256.HashData(_cle, donnees);
		return Convert.ToHexString(hash)[..LongueurSignature];
	}

	private static string NouveauNumero(DateTime dateDepart)
	{
		var suffixe = new char[LongueurSuffixe];
		for (int i = 0; i < suffixe.Length; i++)
			suffixe[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];

		return $"{Prefixe}-{dateDepart:yyyyMMdd}-{new string(suffixe)}";
	}
}