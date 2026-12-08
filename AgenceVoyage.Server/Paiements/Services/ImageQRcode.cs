using QRCoder;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Transforme le texte d'un QR code en image PNG (noir sur blanc).
/// L'image est affichée sur le billet dans l'application et peut être scannée par le contrôleur.
/// </summary>
public static class ImageQrCode
{
	/// <param name="texte">Texte du QR code (BilletDto.CodeQr).</param>
	/// <param name="pixelsParCarre">Taille de chaque petit carré du QR code, en pixels.</param>
	public static byte[] EnPng(string texte, int pixelsParCarre = 10)
	{
		if (string.IsNullOrWhiteSpace(texte))
			throw new ArgumentException("Le texte du QR code est vide.", nameof(texte));

		using var generateur = new QRCodeGenerator();
		// Niveau M : le QR code reste lisible même s'il est abîmé à 15 % (écran rayé, papier plié).
		using var donnees = generateur.CreateQrCode(texte, QRCodeGenerator.ECCLevel.M);
		using var image = new PngByteQRCode(donnees);
		return image.GetGraphic(pixelsParCarre);
	}
}