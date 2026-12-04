using System;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private void StokSekmesiniHazirla()
        {
            StokParcalariListele();
            StokHareketleriniListele();
            StokParcalariComboDoldur();
            StokTedarikcileriComboDoldur();
            StokCalisanlariComboDoldur();
            StokTurleriniComboDoldur();
            cmbStokTur.SelectedIndexChanged += cmbStokTur_SelectedIndexChanged;
        }

        private void StokYenile()
        {
            StokParcalariListele();
            StokHareketleriniListele();
            StokParcalariComboDoldur();
        }
        private void StokParcalariListele()
        {
            GridDoldur(dgvParca, @"
                SELECT
                    ""yedekParcaId"" AS ""Parça No"",
                    ""parcaAdi"" AS ""Parça Adı"",
                    ""parcaAciklamasi"" AS ""Açıklama"",
                    ""birimFiyat"" AS ""Birim Fiyat"",
                    ""stok"" AS ""Mevcut Stok""
                FROM ""YedekParca""
                ORDER BY ""parcaAdi""");
        }

        private void StokHareketleriniListele()
        {
            GridDoldur(dgvHareket, @"
                SELECT
                    sh.""hareketId"" AS ""Hareket No"",
                    yp.""parcaAdi"" AS ""Parça"",
                    sh.""stokHareketTuru"" AS ""Tür"",
                    sh.""miktar"" AS ""Miktar"",
                    COALESCE(t.""firmaAdi"", '-') AS ""Tedarikçi"",
                    c.""ad"" || ' ' || c.""soyad"" AS ""Çalışan"",
                    sh.""hareketTarihi"" AS ""Tarih""
                FROM ""StokHareketi"" sh
                INNER JOIN ""YedekParca"" yp ON sh.""yedekParcaId"" = yp.""yedekParcaId""
                INNER JOIN ""Calisan"" c ON sh.""calisanId"" = c.""calisanId""
                LEFT JOIN ""Tedarikci"" t ON sh.""tedarikciId"" = t.""tedarikciId""
                ORDER BY sh.""hareketTarihi"" DESC, sh.""hareketId"" DESC");
        }

        private void StokParcalariComboDoldur()
        {
            ComboDoldur(cmbStokParca, "ParcaBilgisi", "yedekParcaId", @"
                SELECT ""yedekParcaId"", ""parcaAdi"" || ' (Stok: ' || ""stok"" || ')' AS ""ParcaBilgisi""
                FROM ""YedekParca""
                ORDER BY ""parcaAdi""");
        }

        private void StokTedarikcileriComboDoldur()
        {
            ComboDoldur(cmbStokTedarikci, "firmaAdi", "tedarikciId",
                @"SELECT ""tedarikciId"", ""firmaAdi"" FROM ""Tedarikci"" ORDER BY ""firmaAdi""");
        }

        private void StokCalisanlariComboDoldur()
        {
            ComboDoldur(cmbStokCalisan, "CalisanBilgisi", "calisanId", @"
                SELECT ""calisanId"", ""ad"" || ' ' || ""soyad"" AS ""CalisanBilgisi""
                FROM ""Calisan""
                ORDER BY ""ad"", ""soyad""");
        }
        private void StokTurleriniComboDoldur()
        {
            cmbStokTur.Items.Clear();
            cmbStokTur.Items.Add("Giris");
            cmbStokTur.Items.Add("Cikis");
            cmbStokTur.SelectedIndex = -1;
            cmbStokTedarikci.Enabled = true;
        }
        private void cmbStokTur_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbStokTur.SelectedItem == null)
                return;

            bool giris = cmbStokTur.SelectedItem.ToString() == "Giris";

            cmbStokTedarikci.Enabled = giris;
            if (!giris)
                cmbStokTedarikci.SelectedIndex = -1;
        }

        private void StokFormunuTemizle()
        {
            cmbStokParca.SelectedIndex = -1;
            cmbStokTur.SelectedIndex = -1;
            cmbStokTedarikci.SelectedIndex = -1;
            cmbStokCalisan.SelectedIndex = -1;
            nudStokMiktar.Value = 1;
            cmbStokTedarikci.Enabled = true;
        }

        private void btnStokEkle_Click_1(object sender, EventArgs e)
        {
            int yedekParcaId, calisanId;

            if (!ComboIdAl(cmbStokParca, out yedekParcaId))
            {
                MessageBox.Show("Lütfen bir yedek parça seçin.");
                return;
            }

            if (!ComboIdAl(cmbStokCalisan, out calisanId))
            {
                MessageBox.Show("Lütfen işlemi yapan çalışanı seçin.");
                return;
            }

            if (cmbStokTur.SelectedItem == null)
            {
                MessageBox.Show("Lütfen stok hareket türünü seçin.");
                return;
            }

            string tur = cmbStokTur.SelectedItem.ToString();  
            int miktar = (int)nudStokMiktar.Value;

            if (miktar <= 0)
            {
                MessageBox.Show("Miktar sıfırdan büyük olmalıdır.");
                return;
            }
            int? tedarikciId = null;

            if (tur == "Giris")
            {
                int secilenTedarikci;
                if (!ComboIdAl(cmbStokTedarikci, out secilenTedarikci))
                {
                    MessageBox.Show("Stok girişi için tedarikçi seçmelisiniz.");
                    return;
                }
                tedarikciId = secilenTedarikci;
            }

            try
            {
                if (tur == "Cikis")
                {
                    bool yeterli = BoolOku(Veritabani.Skaler(
                        @"SELECT ""stokKontrol""(?, ?)", yedekParcaId, miktar));

                    if (!yeterli)
                    {
                        MessageBox.Show("Yetersiz stok! Çıkış miktarı mevcut stoktan fazla olamaz.");
                        return;
                    }
                }
                Veritabani.Calistir(@"
                    INSERT INTO ""StokHareketi""
                        (""yedekParcaId"", ""calisanId"", ""tedarikciId"", ""stokHareketTuru"", ""miktar"", ""hareketTarihi"")
                    VALUES (?, ?, ?, ?, ?, CURRENT_TIMESTAMP)",
                    yedekParcaId, calisanId, tedarikciId, tur, miktar);

                MessageBox.Show(tur == "Giris"
                    ? "Stok girişi başarıyla kaydedildi."
                    : "Stok çıkışı başarıyla kaydedildi.");

                StokYenile();
                StokFormunuTemizle();
                TamirParcalariniComboDoldur();  
            }
            catch (Exception ex)
            {
                Hata("Stok hareketi kaydedilirken hata oluştu:", ex);
            }
        }
    }
}

