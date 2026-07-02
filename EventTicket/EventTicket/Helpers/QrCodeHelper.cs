using QRCoder;
using System;

namespace EventTicket.Helpers
{
    public static class QrCodeHelper
    {
        public static string GenerateQrBase64(string qrText)
        {
            if (string.IsNullOrWhiteSpace(qrText))
                return string.Empty;

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = qrCode.GetGraphic(20);

            return Convert.ToBase64String(qrCodeBytes);
        }
    }
}
