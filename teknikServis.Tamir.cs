using System;
using System.Data;
using System.Data.Odbc;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private int? seciliTamirId = null;

        private void TamirSekmesiniHazirla()
        {
            TamirleriListele();
            TamirServisEmirleriniComboDoldur();
            TamirTeknisyenleriniComboDoldur();
            TamirParcalariniComboDoldur();
            TamirFormunuTemizle();
        }
        private void TamirleriListele()
        {
            GridDoldur(dgvTamir, @"
                SELECT
                    t.""tamirId"" AS ""Tamir No"",
                    t.""servisEmriId"" AS ""Servis No"",
                    m.""ad"" || ' ' || m.""soyad"" AS ""Müşteri"",
                    ma.""markaAdi"" || ' ' || mo.""modelAdi"" AS ""Cihaz"",
                    ca.""ad"" || ' ' || ca.""soyad"" AS ""Teknisyen"",
                    t.""iscilikUcreti"" AS ""İşçilik Ücreti"",
                    t.""baslangicTarihi"" AS ""Başlangıç"",
                    t.""bitisTarihi"" AS ""Bitiş"",
                    t.""tamirAciklamasi"" AS ""Açıklama""
                FROM ""TamirIslemi"" t
                INNER JOIN ""ServisEmri"" se ON t.""servisEmriId"" = se.""servisEmriId""
                INNER JOIN ""Cihaz"" c ON se.""cihazId"" = c.""cihazId""
                INNER JOIN ""Musteri"" m ON c.""musteriId"" = m.""musteriId""
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                INNER JOIN ""Calisan"" ca ON t.""calisanId"" = ca.""calisanId""
                ORDER BY t.""tamirId"" DESC");
        }
        private void TamirServisEmirleriniComboDoldur()
        {
            ComboDoldur(cmbTamirServisEmri, "ServisBilgisi", "servisEmriId", @"
                SELECT
                    se.""servisEmriId"",
                    'Servis #' || se.""servisEmriId"" || ' - ' ||
                    m.""ad"" || ' ' || m.""soyad"" || ' - ' ||
                    ma.""markaAdi"" || ' ' || mo.""modelAdi"" AS ""ServisBilgisi""
                FROM ""ServisEmri"" se
                INNER JOIN ""Cihaz"" c ON se.""cihazId"" = c.""cihazId""
                INNER JOIN ""Musteri"" m ON c.""musteriId"" = m.""musteriId""
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                WHERE se.""gercekTeslimTarihi"" IS NULL
                ORDER BY se.""servisEmriId"" DESC");
        }
        private void TamirTeknisyenleriniComboDoldur()
        {
            ComboDoldur(cmbTamirTeknisyen, "TeknisyenBilgisi", "calisanId", @"
                SELECT t.""calisanId"", c.""ad"" || ' ' || c.""soyad"" AS ""TeknisyenBilgisi""
                FROM ""Teknisyen"" t
                INNER JOIN ""Calisan"" c ON t.""calisanId"" = c.""calisanId""
                ORDER BY c.""ad"", c.""soyad""");
        }

        private void TamirParcalariniComboDoldur()
        {
            ComboDoldur(cmbTamirParca, "ParcaBilgisi", "yedekParcaId", @"
                SELECT
                    ""yedekParcaId"",
                    ""parcaAdi"" || ' - Stok: ' || ""stok"" || ' - Fiyat: ' || ""birimFiyat"" AS ""ParcaBilgisi""
                FROM ""YedekParca""
                WHERE ""stok"" > 0
                ORDER BY ""parcaAdi""");
        }

        private void KullanilanParcalariListele(int tamirId)
        {
            GridDoldur(dgvKullanilanParca, @"
                SELECT
                    yp.""parcaAdi"" AS ""Parça"",
                    kp.""miktar"" AS ""Miktar"",
                    kp.""birimFiyat"" AS ""Birim Fiyat"",
                    (kp.""miktar"" * kp.""birimFiyat"") AS ""Toplam""
                FROM ""KullanilanParca"" kp
                INNER JOIN ""YedekParca"" yp ON kp.""yedekParcaId"" = yp.""yedekParcaId""
                WHERE kp.""tamirId"" = ?
                ORDER BY yp.""parcaAdi""", tamirId);
        }
        private void GarantiBilgisiniGoster(int tamirId)
        {
            try
            {
                DataTable tablo = Veritabani.Getir(@"
                    SELECT ""baslangicTarihi"", ""bitisTarihi"", ""garantiKosullari""
                    FROM ""Garanti""
                    WHERE ""tamirId"" = ?
                    ORDER BY ""garantiId"" DESC
                    LIMIT 1", tamirId);

                if (tablo.Rows.Count == 0)
                {
                    lblGarantiDurumu.Text = "Garanti kaydı yok";
                    txtGarantiKosullari.Clear();
                    dtpGarantiBaslangic.Value = DateTime.Today;
                    dtpGarantiBitis.Value = DateTime.Today.AddMonths(3);
                    return;
                }

                DataRow satir = tablo.Rows[0];
                DateTime baslangic = Convert.ToDateTime(satir["baslangicTarihi"]);

                TarihAyarla(dtpGarantiBaslangic, baslangic);
                TarihAyarla(dtpGarantiBitis, Convert.ToDateTime(satir["bitisTarihi"]));
                txtGarantiKosullari.Text = Convert.ToString(satir["garantiKosullari"]);
                bool gecerli = BoolOku(Veritabani.Skaler(@"SELECT ""garantiKontrol""(?)", tamirId));

                if (gecerli)
                    lblGarantiDurumu.Text = "Garanti devam ediyor";
                else if (DateTime.Today < baslangic.Date)
                    lblGarantiDurumu.Text = "Garanti henüz başlamadı";
                else
                    lblGarantiDurumu.Text = "Garanti süresi doldu";
            }
            catch (Exception ex)
            {
                Hata("Garanti bilgisi alınırken hata oluştu:", ex);
            }
        }
        private void TamirFormunuTemizle()
        {
            seciliTamirId = null;

            cmbTamirServisEmri.SelectedIndex = -1;
            cmbTamirTeknisyen.SelectedIndex = -1;
            txtTamirIscilik.Clear();
            txtTamirAciklama.Clear();
            nudParcaMiktar.Value = 1;

            dgvTamir.ClearSelection();
            dgvKullanilanParca.DataSource = null;

            txtGarantiKosullari.Clear();
            lblGarantiDurumu.Text = "Garanti kaydı yok";
            dtpGarantiBaslangic.Value = DateTime.Today;
            dtpGarantiBitis.Value = DateTime.Today.AddMonths(3);
            btnTamirEkle.Enabled = true;
            btnParcaEkle.Enabled = false;
            btnGarantiEkle.Enabled = false;
        }
        private void btnTamirEkle_Click(object sender, EventArgs e)
        {
            int servisEmriId, teknisyenId;
            decimal iscilik;

            if (!ComboIdAl(cmbTamirServisEmri, out servisEmriId))
            {
                MessageBox.Show("Lütfen servis emri seçin.");
                return;
            }

            if (!ComboIdAl(cmbTamirTeknisyen, out teknisyenId))
            {
                MessageBox.Show("Lütfen teknisyen seçin.");
                return;
            }

            if (!OndalikOku(txtTamirIscilik.Text, out iscilik))
            {
                MessageBox.Show("İşçilik ücreti sıfır veya daha büyük geçerli bir sayı olmalıdır.");
                txtTamirIscilik.Focus();
                return;
            }

            string aciklama = txtTamirAciklama.Text.Trim();
            if (aciklama == "")
            {
                MessageBox.Show("Lütfen tamir açıklamasını girin.");
                txtTamirAciklama.Focus();
                return;
            }

            try
            {
                Veritabani.Calistir(@"
                    INSERT INTO ""TamirIslemi""
                        (""servisEmriId"", ""calisanId"", ""tamirAciklamasi"", ""iscilikUcreti"", ""baslangicTarihi"")
                    VALUES (?, ?, ?, ?, CURRENT_TIMESTAMP)",
                    servisEmriId, teknisyenId, aciklama, iscilik);

                MessageBox.Show("Tamir işlemi başarıyla eklendi.");
                TamirleriListele();
                TamirFormunuTemizle();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.FkIhlali)
            {
                MessageBox.Show("Seçilen servis emri veya teknisyen bulunamadı.");
            }
            catch (Exception ex)
            {
                Hata("Tamir eklenirken hata oluştu:", ex);
            }
        }
        private void btnParcaEkle_Click(object sender, EventArgs e)
        {
            if (seciliTamirId == null)
            {
                MessageBox.Show("Önce üst tablodan bir tamir işlemi seçin.");
                return;
            }

            int yedekParcaId;
            if (!ComboIdAl(cmbTamirParca, out yedekParcaId))
            {
                MessageBox.Show("Lütfen yedek parça seçin.");
                return;
            }

            int miktar = (int)nudParcaMiktar.Value;
            if (miktar <= 0)
            {
                MessageBox.Show("Parça miktarı sıfırdan büyük olmalıdır.");
                return;
            }

            try
            {
                bool stokYeterli = BoolOku(Veritabani.Skaler(
                    @"SELECT ""stokKontrol""(?, ?)", yedekParcaId, miktar));

                if (!stokYeterli)
                {
                    MessageBox.Show("Yeterli stok bulunmuyor!");
                    TamirParcalariniComboDoldur();
                    return;
                }
                decimal birimFiyat = Convert.ToDecimal(Veritabani.Skaler(
                    @"SELECT ""birimFiyat"" FROM ""YedekParca"" WHERE ""yedekParcaId"" = ?", yedekParcaId));
                Veritabani.Calistir(@"
                    INSERT INTO ""KullanilanParca"" (""yedekParcaId"", ""tamirId"", ""miktar"", ""birimFiyat"")
                    VALUES (?, ?, ?, ?)",
                    yedekParcaId, seciliTamirId.Value, miktar, birimFiyat);

                MessageBox.Show("Yedek parça tamir işlemine eklendi.");
                KullanilanParcalariListele(seciliTamirId.Value);
                TamirParcalariniComboDoldur();
                StokYenile();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu parça bu tamir işlemine zaten eklenmiş!");
            }
            catch (Exception ex)
            {
                Hata("Parça eklenirken hata oluştu:", ex);
            }
        }
        private void btnGarantiEkle_Click(object sender, EventArgs e)
        {
            if (seciliTamirId == null)
            {
                MessageBox.Show("Önce üst tablodan bir tamir işlemi seçin.");
                return;
            }

            DateTime baslangic = dtpGarantiBaslangic.Value.Date;
            DateTime bitis = dtpGarantiBitis.Value.Date;
            string kosullar = txtGarantiKosullari.Text.Trim();

            if (bitis < baslangic)
            {
                MessageBox.Show("Garanti bitiş tarihi başlangıç tarihinden önce olamaz.");
                return;
            }

            if (kosullar == "")
            {
                MessageBox.Show("Lütfen garanti koşullarını girin.");
                txtGarantiKosullari.Focus();
                return;
            }

            try
            {
                Veritabani.Calistir(@"
                    INSERT INTO ""Garanti"" (""tamirId"", ""baslangicTarihi"", ""bitisTarihi"", ""garantiKosullari"")
                    VALUES (?, ?, ?, ?)",
                    seciliTamirId.Value, baslangic, bitis, kosullar);

                MessageBox.Show("Garanti kaydı başarıyla eklendi.");
                GarantiBilgisiniGoster(seciliTamirId.Value);
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu tamir işlemi için zaten garanti kaydı bulunmaktadır.");
                GarantiBilgisiniGoster(seciliTamirId.Value);
            }
            catch (Exception ex)
            {
                Hata("Garanti eklenirken hata oluştu:", ex);
            }
        }

        private void dgvTamir_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvTamir.Rows.Count)
                return;

            DataGridViewRow satir = dgvTamir.Rows[e.RowIndex];

            if (satir.Cells["Tamir No"].Value == null)
                return;

            try
            {
                seciliTamirId = Convert.ToInt32(satir.Cells["Tamir No"].Value);
                txtTamirIscilik.Text = Convert.ToDecimal(satir.Cells["İşçilik Ücreti"].Value).ToString("0.00");
                txtTamirAciklama.Text = Convert.ToString(satir.Cells["Açıklama"].Value);
                DataTable tablo = Veritabani.Getir(
                    @"SELECT ""servisEmriId"", ""calisanId"" FROM ""TamirIslemi"" WHERE ""tamirId"" = ?",
                    seciliTamirId.Value);

                if (tablo.Rows.Count > 0)
                {
                    cmbTamirServisEmri.SelectedValue = Convert.ToInt32(tablo.Rows[0]["servisEmriId"]);
                    cmbTamirTeknisyen.SelectedValue = Convert.ToInt32(tablo.Rows[0]["calisanId"]);
                }

                KullanilanParcalariListele(seciliTamirId.Value);
                GarantiBilgisiniGoster(seciliTamirId.Value);

                btnTamirEkle.Enabled = false;
                btnParcaEkle.Enabled = true;
                btnGarantiEkle.Enabled = true;
            }
            catch (Exception ex)
            {
                Hata("Tamir bilgileri aktarılırken hata oluştu:", ex);
            }
        }
    }
}
