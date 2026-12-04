using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private void Hata(string baslik, Exception ex)
        {
            MessageBox.Show(baslik + "\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private bool Onayla(string soru, string baslik)
        {
            return MessageBox.Show(soru, baslik, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
        }
        private void GridDoldur(DataGridView grid, string sorgu, params object[] degerler)
        {
            try
            {
                grid.DataSource = Veritabani.Getir(sorgu, degerler);
            }
            catch (Exception ex)
            {
                Hata("Liste yüklenirken hata oluştu:", ex);
            }
        }

        private void ComboDoldur(ComboBox combo, string gorunenAlan, string degerAlani,
                                 string sorgu, params object[] degerler)
        {
            try
            {
                DataTable tablo = Veritabani.Getir(sorgu, degerler);

                combo.DataSource = null;
                combo.DisplayMember = gorunenAlan;
                combo.ValueMember = degerAlani;
                combo.DataSource = tablo;
                combo.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                Hata("Liste yüklenirken hata oluştu:", ex);
            }
        }
        private void SatirSec(DataGridView grid, string kolonAdi, int? id)
        {
            grid.ClearSelection();
            grid.CurrentCell = null;

            if (id == null || !grid.Columns.Contains(kolonAdi))
                return;

            foreach (DataGridViewRow satir in grid.Rows)
            {
                if (Convert.ToInt32(satir.Cells[kolonAdi].Value) == id.Value)
                {
                    grid.CurrentCell = satir.Cells[kolonAdi];
                    satir.Selected = true;
                    return;
                }
            }
        }

        private void KolonGizle(DataGridView grid, params string[] kolonlar)
        {
            foreach (string kolon in kolonlar)
                if (grid.Columns.Contains(kolon))
                    grid.Columns[kolon].Visible = false;
        }
        private static bool ComboIdAl(ComboBox combo, out int id)
        {
            id = 0;
            if (combo.SelectedValue == null)
                return false;
            return int.TryParse(combo.SelectedValue.ToString(), out id);
        }
        private static bool OndalikOku(string metin, out decimal deger)
        {
            metin = (metin ?? "").Trim().Replace(',', '.');
            return decimal.TryParse(metin, NumberStyles.AllowDecimalPoint,
                                    CultureInfo.InvariantCulture, out deger);
        }
        private static string MetinVeyaNull(string metin)
        {
            return string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
        }
        private static bool BoolOku(object deger)
        {
            if (deger == null || deger == DBNull.Value)
                return false;
            if (deger is bool)
                return (bool)deger;

            string s = deger.ToString().Trim().ToLowerInvariant();
            return s == "t" || s == "true" || s == "1";
        }

        private static void TarihAyarla(DateTimePicker dtp, DateTime tarih)
        {
            if (tarih < dtp.MinDate) tarih = dtp.MinDate;
            if (tarih > dtp.MaxDate) tarih = dtp.MaxDate;
            dtp.Value = tarih;
        }
        private void CihazaBagliListeleriYenile()
        {
            CihazlariListele();
            CihazlariServisComboDoldur();
            RandevuCihazlariniComboDoldur();
        }
    }
}
