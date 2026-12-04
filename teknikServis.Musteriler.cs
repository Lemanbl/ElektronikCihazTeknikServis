using System;
using System.Data;
using System.Data.Odbc;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{

    public partial class teknikServis
    {
        private void MusteriSekmesiniHazirla()
        {
            MusterileriListele();
            MusterileriComboDoldur();
        }

        private void MusterileriListele()
        {
            GridDoldur(dgvMusteri, @"SELECT * FROM ""Musteri"" ORDER BY ""musteriId""");
        }


        private void MusterileriComboDoldur()
        {
            ComboDoldur(cmbMusteri, "musteriAdi", "musteriId", @"
                SELECT ""musteriId"", ""ad"" || ' ' || ""soyad"" AS ""musteriAdi""
                FROM ""Musteri""
                ORDER BY ""ad"", ""soyad""");
        }


        private void MusteriDegisikliginiYansit()
        {
            MusterileriListele();
            MusterileriComboDoldur();
            CihazaBagliListeleriYenile();
        }

        private void MusteriFormunuTemizle()
        {
            AdTxt.Clear();
            SoyadTxt.Clear();
            TelefonTxt.Clear();
            EmailTxt.Clear();
        }


        private bool MusteriFormuGecerliMi()
        {
            if (string.IsNullOrWhiteSpace(AdTxt.Text) ||
                string.IsNullOrWhiteSpace(SoyadTxt.Text) ||
                string.IsNullOrWhiteSpace(TelefonTxt.Text))
            {
                MessageBox.Show("Lütfen ad, soyad ve telefon alanlarını doldurunuz!");
                return false;
            }

            string telefon = TelefonTxt.Text.Trim();
            int rakamSayisi = telefon.Replace(" ", "").Replace("+", "").Length;

            if (!Regex.IsMatch(telefon, @"^\+?[0-9 ]{10,19}$") ||
                rakamSayisi < 10 || rakamSayisi > 15)
            {
                MessageBox.Show("Geçerli bir telefon numarası giriniz!");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(EmailTxt.Text) &&
                !Regex.IsMatch(EmailTxt.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Geçerli bir e-posta adresi giriniz!");
                return false;
            }

            return true;
        }

        private void btnMusteriEkle_Click(object sender, EventArgs e)
        {
            if (!MusteriFormuGecerliMi())
                return;

            try
            {
                Veritabani.Calistir(
                    @"INSERT INTO ""Musteri"" (""ad"", ""soyad"", ""telefon"", ""email"")
                      VALUES (?, ?, ?, ?)",
                    AdTxt.Text.Trim(),
                    SoyadTxt.Text.Trim(),
                    TelefonTxt.Text.Trim(),
                    MetinVeyaNull(EmailTxt.Text));

                MessageBox.Show("Müşteri başarıyla eklendi.");
                MusteriFormunuTemizle();
                MusteriDegisikliginiYansit();
            }
            catch (Exception ex)
            {
                Hata("Müşteri eklenirken hata oluştu:", ex);
            }
        }

        private void btnMusteriGuncelle_Click(object sender, EventArgs e)
        {
            if (dgvMusteri.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen güncellemek istediğiniz müşteriyi seçiniz!");
                return;
            }

            if (!MusteriFormuGecerliMi())
                return;

            int musteriId = Convert.ToInt32(dgvMusteri.SelectedRows[0].Cells["musteriId"].Value);

            try
            {
                int sonuc = Veritabani.Calistir(
                    @"UPDATE ""Musteri""
                      SET ""ad"" = ?, ""soyad"" = ?, ""telefon"" = ?, ""email"" = ?
                      WHERE ""musteriId"" = ?",
                    AdTxt.Text.Trim(),
                    SoyadTxt.Text.Trim(),
                    TelefonTxt.Text.Trim(),
                    MetinVeyaNull(EmailTxt.Text),
                    musteriId);

                if (sonuc > 0)
                {
                    MessageBox.Show("Müşteri başarıyla güncellendi.");
                    MusteriFormunuTemizle();
                }
                else
                {
                    MessageBox.Show("Müşteri bulunamadı!");
                }

                MusteriDegisikliginiYansit();
            }
            catch (Exception ex)
            {
                Hata("Müşteri güncellenirken hata oluştu:", ex);
            }
        }

        private void btnMusteriSil_Click(object sender, EventArgs e)
        {
            if (dgvMusteri.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen silmek istediğiniz müşteriyi seçiniz!");
                return;
            }

            if (!Onayla("Bu müşteriyi silmek istediğinize emin misiniz?", "Silme Onayı"))
                return;

            int musteriId = Convert.ToInt32(dgvMusteri.SelectedRows[0].Cells["musteriId"].Value);

            try
            {
                int sonuc = Veritabani.Calistir(
                    @"DELETE FROM ""Musteri"" WHERE ""musteriId"" = ?", musteriId);

                if (sonuc > 0)
                {
                    MessageBox.Show("Müşteri başarıyla silindi.");
                    MusteriFormunuTemizle();
                }
                else
                {
                    MessageBox.Show("Müşteri bulunamadı!");
                }

                MusteriDegisikliginiYansit();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.FkIhlali)
            {
                MessageBox.Show("Bu müşteriye ait cihazlar bulunduğu için müşteri silinemiyor!");
            }
            catch (Exception ex)
            {
                Hata("Müşteri silinirken hata oluştu:", ex);
            }
        }

        private void btnMusteriTemizle_Click(object sender, EventArgs e)
        {
            MusteriFormunuTemizle();
        }

        private void btnMusteriAra_Click(object sender, EventArgs e)
        {
            string aranan = "%" + txtAra.Text.Trim() + "%";

            try
            {
                DataTable tablo = Veritabani.Getir(
                    @"SELECT * FROM ""Musteri""
                      WHERE ""ad"" ILIKE ? OR ""soyad"" ILIKE ? OR ""telefon"" ILIKE ?
                      ORDER BY ""musteriId""",
                    aranan, aranan, aranan);

                dgvMusteri.DataSource = tablo;

                if (tablo.Rows.Count == 0)
                    MessageBox.Show("Müşteri bulunamadı!");
            }
            catch (Exception ex)
            {
                Hata("Arama sırasında hata oluştu:", ex);
            }
        }

        private void dgvMusteri_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            DataGridViewRow satir = dgvMusteri.Rows[e.RowIndex];

            AdTxt.Text = Convert.ToString(satir.Cells["ad"].Value);
            SoyadTxt.Text = Convert.ToString(satir.Cells["soyad"].Value);
            TelefonTxt.Text = Convert.ToString(satir.Cells["telefon"].Value);
            EmailTxt.Text = Convert.ToString(satir.Cells["email"].Value);   
        }
    }
}
