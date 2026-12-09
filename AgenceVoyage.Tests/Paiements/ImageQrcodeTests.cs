using AgenceVoyage.Server.Paiements.Services;
using Xunit;

namespace AgenceVoyage.Tests.Paiements;

public class ImageQrCodeTests
{
	[Fact]
	public void L_image_produite_est_un_vrai_fichier_PNG()
	{
		byte[] png = ImageQrCode.EnPng("HV1|HV-20261210-7K3P|test|0123456789ABCDEF");

		// Tout fichier PNG commence par ces 4 octets : 0x89 'P' 'N' 'G'
		Assert.True(png.Length > 100);
		Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
	}

	[Fact]
	public void Deux_billets_differents_donnent_deux_images_differentes()
	{
		byte[] image1 = ImageQrCode.EnPng("HV1|HV-20261210-AAAA|x|1111");
		byte[] image2 = ImageQrCode.EnPng("HV1|HV-20261210-BBBB|x|2222");

		Assert.NotEqual(image1, image2);
	}

	[Fact]
	public void Un_texte_vide_est_refuse()
	{
		Assert.Throws<ArgumentException>(() => ImageQrCode.EnPng(""));
	}
}