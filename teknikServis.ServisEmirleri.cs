using System;
using System.Data;
using System.Data.Odbc;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private const string ServisEmriSecimi = @"
            SELECT
                se.""servisEmriId"" AS ""Servis No"",
                m.""ad"" || ' ' || m.""soyad"" AS ""Müşteri"",
                ma.""markaAdi"" AS ""Marka"",
                mo.""modelAdi"" AS ""Model"",
                c.""seriNo"" AS ""Seri No"",
                sd.""durumAdi"" AS ""Durum"",
                se.""kabulTarihi"" AS ""Kabul Tarihi"",
                se.""tahminiTeslimTarihi"" AS ""Tahmini Teslim""
            FROM ""ServisEmri"" se
            INNER JOIN ""Cihaz"" c ON se.""cihazId"" = c.""cihazId""
            INNER JOIN ""Musteri"" m ON c.""musteriId"" = m.""musteriId""
            INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
            INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
            INNER JOIN ""ServisDurumu"" sd ON se.""durumId"" = sd.""durumId""";

        private const string CalisanSorgusu = @"
            SELECT ""calisanId"", ""ad"" || ' ' || ""soyad"" AS ""calisanAdi""
            FROM ""Calisan""
            ORDER BY ""ad"", ""soyad""";

        private void ServisSekmesiniHazirla()
        {
            ServisEmirleriniListele();
            CihazlariServisComboDoldur();
            CalisanlariServisComboDoldur();
            ServisDurumlariniComboDoldur();
            OdemeYontemleriniComboDoldur();
        }
        private void ServisEmirleriniListele(int? seciliId = null)
        {
            GridDoldur(dgvServisEmri, ServisEmriSecimi + @" ORDER BY se.""servisEmriId"" DESC");
            SatirSec(dgvServisEmri, "Servis No", seciliId);
            ServisOdemePaneliniGuncelle();
        }
        private void CihazlariServisComboDoldur()
        {
            ComboDoldur(cmbCihaz, "cihazBilgi", "cihazId", @"
                SELECT
                    c.""cihazId"",
                    ma.""markaAdi"" || ' ' || mo.""modelAdi"" || ' - ' ||
                    COALESCE(c.""seriNo"", 'Seri No Yok') AS ""cihazBilgi""
                FROM ""Cihaz"" c
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                WHERE NOT EXISTS (
                    SELECT 1 FROM ""ServisEmri"" se
                    WHERE se.""cihazId"" = c.""cihazId""
                      AND se.""gercekTeslimTarihi"" IS NULL)
                ORDER BY c.""cihazId""");
        }

        private void CalisanlariServisComboDoldur()
        {
            ComboDoldur(cmbCalisan, "calisanAdi", "calisanId", CalisanSorgusu);   
            ComboDoldur(cmbCalisan2, "calisanAdi", "calisanId", CalisanSorgusu);   
        }

        private void ServisDurumlariniComboDoldur()
        {
            ComboDoldur(cmbDurum, "durumAdi", "durumId",
                @"SELECT ""durumId"", ""durumAdi"" FROM ""ServisDurumu"" ORDER BY ""durumId""");
        }

        private void OdemeYontemleriniComboDoldur()
        {
            ComboDoldur(cmbOdemeYontemi, "yontemAdi", "yontemId",
                @"SELECT ""yontemId"", ""yontemAdi"" FROM ""OdemeYontemi"" ORDER BY ""yontemId""");
        }
        private int? SeciliServisEmriIdGetir()
        {
            if (dgvServisEmri.CurrentRow == null || !dgvServisEmri.Columns.Contains("Servis No"))
                return null;

            int servisId;
            if (int.TryParse(Convert.ToString(dgvServisEmri.CurrentRow.Cells["Servis No"].Value), out servisId))
                return servisId;

            return null;
        }
        private void btnEmirEkle_Click(object sender, EventArgs e)
        {
            int cihazId, calisanId;

            if (!ComboIdAl(cmbCihaz, out cihazId) || !ComboIdAl(cmbCalisan, out calisanId))
            {
                MessageBox.Show("Lütfen cihaz ve çalışan seçiniz!");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtSikayet.Text))
            {
                MessageBox.Show("Lütfen cihazın şikayetini giriniz!");
                txtSikayet.Focus();
                return;
            }

            if (dtpTahminiTeslim.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Tahmini teslim tarihi bugünden önce olamaz!");
                return;
            }

            try
            {
                Veritabani.Calistir(@"
                    INSERT INTO ""ServisEmri""
                        (""cihazId"", ""calisanId"", ""durumId"", ""tahminiTeslimTarihi"", ""sikayet"")
                    VALUES
                        (?, ?,
                         (SELECT ""durumId"" FROM ""ServisDurumu"" WHERE ""durumAdi"" = 'Beklemede'),
                         ?, ?)",
                    cihazId, calisanId, dtpTahminiTeslim.Value.Date, txtSikayet.Text.Trim());

                MessageBox.Show("Servis emri başarıyla oluşturuldu!");

                cmbCalisan.SelectedIndex = -1;
                txtSikayet.Clear();
                dtpTahminiTeslim.Value = DateTime.Today;

                ServisEmirleriniListele();
                CihazlariServisComboDoldur();
                TamirServisEmirleriniComboDoldur();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu cihaz için zaten aktif bir servis emri bulunmaktadır!");
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.FkIhlali)
            {
                MessageBox.Show("Seçilen cihaz, çalışan veya servis durumu veritabanında bulunamadı.");
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.CheckIhlali)
            {
                MessageBox.Show("Tahmini teslim tarihi kabul tarihinden önce olamaz!");
            }
            catch (Exception ex)
            {
                Hata("Servis emri oluşturulurken hata oluştu:", ex);
            }
        }
        private void btnServisAra_Click(object sender, EventArgs e)
        {
            string aranan = txtServisAra.Text.Trim();

            if (aranan == "")
            {
                ServisEmirleriniListele();
                return;
            }

            string filtre = "%" + aranan + "%";
            object[] parametreler = new object[8];
            for (int i = 0; i < parametreler.Length; i++)
                parametreler[i] = filtre;

            GridDoldur(dgvServisEmri, ServisEmriSecimi + @"
                WHERE CAST(se.""servisEmriId"" AS TEXT) ILIKE ?
                   OR (m.""ad"" || ' ' || m.""soyad"") ILIKE ?
                   OR m.""ad"" ILIKE ?
                   OR m.""soyad"" ILIKE ?
                   OR ma.""markaAdi"" ILIKE ?
                   OR mo.""modelAdi"" ILIKE ?
                   OR COALESCE(c.""seriNo"", '') ILIKE ?
                   OR sd.""durumAdi"" ILIKE ?
                ORDER BY se.""servisEmriId"" DESC", parametreler);

            SatirSec(dgvServisEmri, "Servis No", null);
            ServisOdemePaneliniGuncelle();
        }
        private void btnDurumGuncelle_Click(object sender, EventArgs e)
        {
            int? servisId = SeciliServisEmriIdGetir();
            if (servisId == null)
            {
                MessageBox.Show("Lütfen güncellenecek servis emrini seçiniz!");
                return;
            }

            int durumId, calisanId;
            if (!ComboIdAl(cmbDurum, out durumId) || !ComboIdAl(cmbCalisan2, out calisanId))
            {
                MessageBox.Show("Lütfen yeni durum ve işlemi yapan çalışanı seçiniz!");
                return;
            }

            try
            {
                Veritabani.Calistir(@"CALL ""servisDurumGuncelle""(?, ?, ?)",
                    servisId.Value, durumId, calisanId);

                MessageBox.Show("Servis durumu başarıyla güncellendi!");

                ServisEmirleriniListele(servisId.Value);   
                CihazlariServisComboDoldur();
                TamirServisEmirleriniComboDoldur();
            }
            catch (Exception ex)
            {
                Hata("Durum güncellenirken hata oluştu:", ex);
            }
        }
        private void dgvServisEmri_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            ServisOdemePaneliniGuncelle();
        }
        private void ServisOdemePaneliniGuncelle()
        {
            int? servisId = SeciliServisEmriIdGetir();

            if (servisId == null)
            {
                dgvOdeme.DataSource = null;
                lblToplamUcret.Text = "0,00 TL";
                lblOdenen.Text = "0,00 TL";
                lblKalanBorc.Text = "0,00 TL";
                return;
            }

            OdemeleriListele(servisId.Value);
            UcretBilgileriniGuncelle(servisId.Value);
        }

        private void OdemeleriListele(int servisId)
        {
            GridDoldur(dgvOdeme, @"
                SELECT
                    o.""odemeTarihi"" AS ""Tarih"",
                    oy.""yontemAdi"" AS ""Yöntem"",
                    o.""tutar"" AS ""Tutar""
                FROM ""Odeme"" o
                INNER JOIN ""OdemeYontemi"" oy ON o.""yontemId"" = oy.""yontemId""
                WHERE o.""servisEmriId"" = ?
                ORDER BY o.""odemeTarihi"" DESC", servisId);
        }

        private void UcretBilgileriniGuncelle(int servisId)
        {
            try
            {
                decimal toplam = Convert.ToDecimal(Veritabani.Skaler(
                    @"SELECT ""toplamUcretHesapla""(?)", servisId));

                decimal odenen = Convert.ToDecimal(Veritabani.Skaler(
                    @"SELECT COALESCE(SUM(""tutar""), 0) FROM ""Odeme"" WHERE ""servisEmriId"" = ?",
                    servisId));

                decimal kalan = Convert.ToDecimal(Veritabani.Skaler(
                    @"SELECT ""kalanBorcHesapla""(?)", servisId));

                lblToplamUcret.Text = toplam.ToString("N2") + " TL";
                lblOdenen.Text = odenen.ToString("N2") + " TL";
                lblKalanBorc.Text = kalan.ToString("N2") + " TL";
            }
            catch (Exception ex)
            {
                Hata("Ücret bilgileri hesaplanırken hata oluştu:", ex);
            }
        }

        private void btnOdemeEkle_Click(object sender, EventArgs e)
        {
            int? servisId = SeciliServisEmriIdGetir();
            if (servisId == null)
            {
                MessageBox.Show("Lütfen ödeme yapılacak servis emrini seçiniz!");
                return;
            }

            int yontemId;
            if (!ComboIdAl(cmbOdemeYontemi, out yontemId))
            {
                MessageBox.Show("Lütfen ödeme yöntemi seçiniz!");
                return;
            }

            decimal tutar;
            if (!OndalikOku(txtOdemeTutari.Text, out tutar) || tutar <= 0)
            {
                MessageBox.Show("Geçerli ve sıfırdan büyük bir ödeme tutarı giriniz!");
                txtOdemeTutari.Focus();
                return;
            }

            try
            {
                string durum = Convert.ToString(Veritabani.Skaler(@"
                    SELECT sd.""durumAdi""
                    FROM ""ServisEmri"" se
                    INNER JOIN ""ServisDurumu"" sd ON se.""durumId"" = sd.""durumId""
                    WHERE se.""servisEmriId"" = ?", servisId.Value));

                if (durum == "Iptal edildi")
                {
                    MessageBox.Show("İptal edilmiş servis emrine ödeme eklenemez!");
                    return;
                }

                decimal kalanBorc = Convert.ToDecimal(Veritabani.Skaler(
                    @"SELECT ""kalanBorcHesapla""(?)", servisId.Value));

                if (kalanBorc <= 0)
                {
                    MessageBox.Show("Bu servis emrinin ödenecek borcu bulunmamaktadır!");
                    return;
                }

                if (tutar > kalanBorc)
                {
                    MessageBox.Show("Girilen ödeme kalan borçtan fazla olamaz!\nKalan borç: " +
                                    kalanBorc.ToString("N2") + " TL");
                    return;
                }

                Veritabani.Calistir(
                    @"INSERT INTO ""Odeme"" (""servisEmriId"", ""yontemId"", ""tutar"") VALUES (?, ?, ?)",
                    servisId.Value, yontemId, tutar);

                MessageBox.Show("Ödeme başarıyla eklendi!");
                txtOdemeTutari.Clear();
                cmbOdemeYontemi.SelectedIndex = -1;

                ServisOdemePaneliniGuncelle();
            }
            catch (Exception ex)
            {
                Hata("Ödeme eklenirken hata oluştu:", ex);
            }
        }
    }
}
