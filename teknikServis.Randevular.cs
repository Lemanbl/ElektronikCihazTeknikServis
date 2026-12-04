using System;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private int? seciliRandevuId = null;

        private void RandevuSekmesiniHazirla()
        {
            RandevulariListele();
            RandevuCihazlariniComboDoldur();
            RandevuCalisanlariniComboDoldur();
            RandevuFormunuTemizle();
        }

        private void RandevulariListele()
        {
            GridDoldur(dgvRandevu, @"
                SELECT
                    r.""randevuId"" AS ""Randevu No"",
                    r.""cihazId"" AS ""Cihaz ID"",
                    m.""ad"" || ' ' || m.""soyad"" AS ""Müşteri"",
                    ma.""markaAdi"" AS ""Marka"",
                    mo.""modelAdi"" AS ""Model"",
                    c.""seriNo"" AS ""Seri No"",
                    r.""calisanId"" AS ""Çalışan ID"",
                    ca.""ad"" || ' ' || ca.""soyad"" AS ""Çalışan"",
                    r.""randevuTarihi"" AS ""Randevu Tarihi"",
                    r.""aciklama"" AS ""Açıklama""
                FROM ""Randevu"" r
                INNER JOIN ""Cihaz"" c ON r.""cihazId"" = c.""cihazId""
                INNER JOIN ""Musteri"" m ON c.""musteriId"" = m.""musteriId""
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                INNER JOIN ""Calisan"" ca ON r.""calisanId"" = ca.""calisanId""
                ORDER BY r.""randevuTarihi"" DESC, r.""randevuId"" DESC");

            KolonGizle(dgvRandevu, "Cihaz ID", "Çalışan ID");
        }

        private void RandevuCihazlariniComboDoldur()
        {
            ComboDoldur(cmbRandevuCihaz, "CihazBilgisi", "cihazId", @"
                SELECT
                    c.""cihazId"",
                    m.""ad"" || ' ' || m.""soyad"" || ' - ' ||
                    ma.""markaAdi"" || ' ' || mo.""modelAdi"" ||
                    ' (' || COALESCE(c.""seriNo"", 'Seri no yok') || ')' AS ""CihazBilgisi""
                FROM ""Cihaz"" c
                INNER JOIN ""Musteri"" m ON c.""musteriId"" = m.""musteriId""
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                ORDER BY m.""ad"", m.""soyad"", ma.""markaAdi"", mo.""modelAdi""");
        }

        private void RandevuCalisanlariniComboDoldur()
        {
            ComboDoldur(cmbRandevuCalisan, "CalisanBilgisi", "calisanId", @"
                SELECT ""calisanId"", ""ad"" || ' ' || ""soyad"" AS ""CalisanBilgisi""
                FROM ""Calisan""
                ORDER BY ""ad"", ""soyad""");
        }
        private void RandevuFormunuTemizle()
        {
            seciliRandevuId = null;

            cmbRandevuCihaz.SelectedIndex = -1;
            cmbRandevuCalisan.SelectedIndex = -1;
            dtpRandevuTarihi.Value = DateTime.Today;
            txtRandevuAciklama.Clear();

            dgvRandevu.ClearSelection();

            btnRandevuEkle.Enabled = true;
            btnRandevuGuncelle.Enabled = false;
            btnRandevuSil.Enabled = false;
        }

        private bool RandevuFormunuOku(bool gecmisTarihiReddet, out int cihazId, out int calisanId,
                                       out DateTime tarih, out string aciklama)
        {
            tarih = dtpRandevuTarihi.Value;
            aciklama = txtRandevuAciklama.Text.Trim();
            calisanId = 0;

            if (!ComboIdAl(cmbRandevuCihaz, out cihazId))
            {
                MessageBox.Show("Lütfen bir cihaz seçin.");
                return false;
            }

            if (!ComboIdAl(cmbRandevuCalisan, out calisanId))
            {
                MessageBox.Show("Lütfen randevudan sorumlu çalışanı seçin.");
                return false;
            }

            if (gecmisTarihiReddet && tarih.Date < DateTime.Today)
            {
                MessageBox.Show("Randevu tarihi geçmiş bir tarih olamaz.");
                return false;
            }

            if (aciklama == "")
            {
                MessageBox.Show("Lütfen randevu açıklamasını girin.");
                txtRandevuAciklama.Focus();
                return false;
            }

            return true;
        }

        private void btnRandevuEkle_Click_1(object sender, EventArgs e)
        {
            int cihazId, calisanId;
            DateTime tarih;
            string aciklama;

            if (!RandevuFormunuOku(true, out cihazId, out calisanId, out tarih, out aciklama))
                return;

            try
            {
                Veritabani.Calistir(
                    @"INSERT INTO ""Randevu"" (""cihazId"", ""calisanId"", ""randevuTarihi"", ""aciklama"")
                      VALUES (?, ?, ?, ?)",
                    cihazId, calisanId, tarih, aciklama);

                MessageBox.Show("Randevu başarıyla eklendi.");
                RandevulariListele();
                RandevuFormunuTemizle();
            }
            catch (Exception ex)
            {
                Hata("Randevu eklenirken hata oluştu:", ex);
            }
        }

        private void btnRandevuGuncelle_Click_1(object sender, EventArgs e)
        {
            if (seciliRandevuId == null)
            {
                MessageBox.Show("Lütfen güncellenecek randevuyu tablodan seçin.");
                return;
            }

            int cihazId, calisanId;
            DateTime tarih;
            string aciklama;

            if (!RandevuFormunuOku(false, out cihazId, out calisanId, out tarih, out aciklama))
                return;

            try
            {
                int etkilenen = Veritabani.Calistir(
                    @"UPDATE ""Randevu""
                      SET ""cihazId"" = ?, ""calisanId"" = ?, ""randevuTarihi"" = ?, ""aciklama"" = ?
                      WHERE ""randevuId"" = ?",
                    cihazId, calisanId, tarih, aciklama, seciliRandevuId.Value);

                if (etkilenen == 0)
                {
                    MessageBox.Show("Güncellenecek randevu bulunamadı.");
                    return;
                }

                MessageBox.Show("Randevu başarıyla güncellendi.");
                RandevulariListele();
                RandevuFormunuTemizle();
            }
            catch (Exception ex)
            {
                Hata("Randevu güncellenirken hata oluştu:", ex);
            }
        }

        private void btnRandevuSil_Click(object sender, EventArgs e)
        {
            if (seciliRandevuId == null)
            {
                MessageBox.Show("Lütfen silinecek randevuyu tablodan seçin.");
                return;
            }

            if (!Onayla("Seçili randevuyu silmek istediğinize emin misiniz?", "Randevu Sil"))
                return;

            try
            {
                int etkilenen = Veritabani.Calistir(
                    @"DELETE FROM ""Randevu"" WHERE ""randevuId"" = ?", seciliRandevuId.Value);

                if (etkilenen == 0)
                {
                    MessageBox.Show("Silinecek randevu bulunamadı.");
                    return;
                }

                MessageBox.Show("Randevu başarıyla silindi.");
                RandevulariListele();
                RandevuFormunuTemizle();
            }
            catch (Exception ex)
            {
                Hata("Randevu silinirken hata oluştu:", ex);
            }
        }

        private void btnRandevuTemizle_Click(object sender, EventArgs e)
        {
            RandevuFormunuTemizle();
        }

        private void dgvRandevu_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvRandevu.Rows.Count)
                return;

            DataGridViewRow satir = dgvRandevu.Rows[e.RowIndex];

            if (satir.Cells["Randevu No"].Value == null)
                return;

            try
            {
                seciliRandevuId = Convert.ToInt32(satir.Cells["Randevu No"].Value);

                cmbRandevuCihaz.SelectedValue = Convert.ToInt32(satir.Cells["Cihaz ID"].Value);
                cmbRandevuCalisan.SelectedValue = Convert.ToInt32(satir.Cells["Çalışan ID"].Value);

                object tarih = satir.Cells["Randevu Tarihi"].Value;
                if (tarih != null && tarih != DBNull.Value)
                    TarihAyarla(dtpRandevuTarihi, Convert.ToDateTime(tarih));

                txtRandevuAciklama.Text = Convert.ToString(satir.Cells["Açıklama"].Value);
                btnRandevuEkle.Enabled = false;
                btnRandevuGuncelle.Enabled = true;
                btnRandevuSil.Enabled = true;
            }
            catch (Exception ex)
            {
                Hata("Seçilen randevu forma aktarılırken hata oluştu:", ex);
            }
        }
    }
}
