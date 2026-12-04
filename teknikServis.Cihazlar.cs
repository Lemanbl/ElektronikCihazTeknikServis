using System;
using System.Data;
using System.Data.Odbc;
using System.Windows.Forms;
using Microsoft.VisualBasic;
using teknikServis.Data;

namespace teknikServis
{
    public partial class teknikServis
    {
        private class CihazVerisi
        {
            public int MusteriId;
            public int ModelId;
            public string Tur;
            public string SeriNo;
            public DateTime? SatinAlma;
            public decimal? Ekran;

            public string Imei;
            public string TelefonOS;
            public int? Ram;
            public string Islemci;
            public int? Depolama;
            public string TabletOS;
        }

        private void CihazSekmesiniHazirla()
        {
            CihazlariListele();
            MarkalariComboDoldur();
        }


        private void CihazlariListele()
        {
            GridDoldur(dgvCihaz, @"
                SELECT
                    c.""cihazId"",
                    mu.""ad"" || ' ' || mu.""soyad"" AS ""Müşteri"",
                    ma.""markaAdi"" AS ""Marka"",
                    mo.""modelAdi"" AS ""Model"",
                    mo.""cihazTuru"" AS ""Cihaz Türü"",
                    c.""seriNo"" AS ""Seri No"",
                    c.""satinAlmaTarihi"" AS ""Satın Alma Tarihi"",
                    c.""ekranBoyutu"" AS ""Ekran Boyutu""
                FROM ""Cihaz"" c
                INNER JOIN ""Musteri"" mu ON c.""musteriId"" = mu.""musteriId""
                INNER JOIN ""Model"" mo ON c.""modelId"" = mo.""modelId""
                INNER JOIN ""Marka"" ma ON mo.""markaId"" = ma.""markaId""
                ORDER BY c.""cihazId""");
        }

        private void MarkalariComboDoldur()
        {
            ComboDoldur(cmbMarka, "markaAdi", "markaId",
                @"SELECT ""markaId"", ""markaAdi"" FROM ""Marka"" ORDER BY ""markaAdi""");
        }

        private void ModelleriComboDoldur()
        {
            if (cmbMarka.SelectedValue == null || cmbMarka.SelectedValue is DataRowView)
            {
                cmbModel.DataSource = null;
                return;
            }

            ComboDoldur(cmbModel, "modelAdi", "modelId",
                @"SELECT ""modelId"", ""modelAdi"", ""cihazTuru""
                  FROM ""Model"" WHERE ""markaId"" = ? ORDER BY ""modelAdi""",
                Convert.ToInt32(cmbMarka.SelectedValue));
        }


        private void cmbMarka_SelectedIndexChanged(object sender, EventArgs e)
        {
            ModelleriComboDoldur();
        }

        private void cmbModel_SelectedIndexChanged(object sender, EventArgs e)
        {
            DataRowView satir = cmbModel.SelectedItem as DataRowView;
            TurPaneliniGoster(satir == null ? "" : satir["cihazTuru"].ToString());
        }

        private void TurPaneliniGoster(string tur)
        {
            txtCihazTuru.Text = tur;
            pnlTelefon.Visible = tur == "Telefon";
            pnlLaptop.Visible = tur == "DizustuBilgisayar";
            pnlTablet.Visible = tur == "Tablet";
        }


        private bool CihazFormunuOku(out CihazVerisi v)
        {
            v = null;

            if (cmbMusteri.SelectedValue == null || cmbModel.SelectedValue == null)
            {
                MessageBox.Show("Lütfen müşteri ve model seçiniz!");
                return false;
            }

            DataRowView modelSatiri = cmbModel.SelectedItem as DataRowView;
            if (modelSatiri == null)
            {
                MessageBox.Show("Lütfen geçerli bir model seçiniz!");
                return false;
            }

            CihazVerisi yeni = new CihazVerisi();
            yeni.MusteriId = Convert.ToInt32(cmbMusteri.SelectedValue);
            yeni.ModelId = Convert.ToInt32(cmbModel.SelectedValue);
            yeni.Tur = modelSatiri["cihazTuru"].ToString();


            if (txtSeriNo.Text.Trim().Length > 100)
            {
                MessageBox.Show("Seri numarası en fazla 100 karakter olabilir!");
                return false;
            }
            yeni.SeriNo = MetinVeyaNull(txtSeriNo.Text);
            yeni.SatinAlma = dtpSatinAlma.Checked ? (DateTime?)dtpSatinAlma.Value.Date : null;

            if (!string.IsNullOrWhiteSpace(txtEkranBoyutu.Text))
            {
                decimal ekran;
                if (!OndalikOku(txtEkranBoyutu.Text, out ekran) || ekran <= 0)
                {
                    MessageBox.Show("Geçerli bir ekran boyutu giriniz!");
                    return false;
                }
                yeni.Ekran = ekran;
            }


            if (yeni.Tur == "Telefon")
            {
                if (txtIMEI.Text.Trim().Length > 15 || txtTelefonOS.Text.Trim().Length > 50)
                {
                    MessageBox.Show("IMEI en fazla 15, işletim sistemi en fazla 50 karakter olabilir!");
                    return false;
                }
                yeni.Imei = MetinVeyaNull(txtIMEI.Text);
                yeni.TelefonOS = MetinVeyaNull(txtTelefonOS.Text);
            }
            else if (yeni.Tur == "DizustuBilgisayar")
            {
                if (!string.IsNullOrWhiteSpace(txtRAM.Text))
                {
                    int ram;
                    if (!int.TryParse(txtRAM.Text.Trim(), out ram) || ram <= 0)
                    {
                        MessageBox.Show("RAM değeri 0'dan büyük bir tam sayı olmalıdır!");
                        return false;
                    }
                    yeni.Ram = ram;
                }
                if (txtIslemci.Text.Trim().Length > 100)
                {
                    MessageBox.Show("İşlemci modeli en fazla 100 karakter olabilir!");
                    return false;
                }
                yeni.Islemci = MetinVeyaNull(txtIslemci.Text);
            }
            else if (yeni.Tur == "Tablet")
            {
                if (!string.IsNullOrWhiteSpace(txtDepolama.Text))
                {
                    int depolama;
                    if (!int.TryParse(txtDepolama.Text.Trim(), out depolama) || depolama <= 0)
                    {
                        MessageBox.Show("Depolama alanı 0'dan büyük bir tam sayı olmalıdır!");
                        return false;
                    }
                    yeni.Depolama = depolama;
                }
                if (txtTabletOS.Text.Trim().Length > 50)
                {
                    MessageBox.Show("İşletim sistemi en fazla 50 karakter olabilir!");
                    return false;
                }
                yeni.TabletOS = MetinVeyaNull(txtTabletOS.Text);
            }

            v = yeni;
            return true;
        }


        private int CihazKaydet(CihazVerisi v, int? cihazId)
        {
            using (OdbcConnection con = Veritabani.BaglantiAl())
            {
                con.Open();

                using (OdbcTransaction tr = con.BeginTransaction())
                {
                    try
                    {
                        int id;

                        if (cihazId == null)
                        {
                            id = Convert.ToInt32(Veritabani.Skaler(con, tr,
                                @"INSERT INTO ""Cihaz""
                                    (""musteriId"", ""modelId"", ""seriNo"", ""satinAlmaTarihi"", ""ekranBoyutu"")
                                  VALUES (?, ?, ?, ?, ?)
                                  RETURNING ""cihazId""",
                                v.MusteriId, v.ModelId, v.SeriNo, v.SatinAlma, v.Ekran));
                        }
                        else
                        {
                            id = cihazId.Value;

                            Veritabani.Calistir(con, tr,
                                @"UPDATE ""Cihaz""
                                  SET ""musteriId"" = ?, ""modelId"" = ?, ""seriNo"" = ?,
                                      ""satinAlmaTarihi"" = ?, ""ekranBoyutu"" = ?
                                  WHERE ""cihazId"" = ?",
                                v.MusteriId, v.ModelId, v.SeriNo, v.SatinAlma, v.Ekran, id);

                            foreach (string altTablo in new[] { "Telefon", "DizustuBilgisayar", "Tablet" })
                            {
                                Veritabani.Calistir(con, tr,
                                    "DELETE FROM \"" + altTablo + "\" WHERE \"cihazId\" = ?", id);
                            }
                        }

                        AltTabloyaEkle(con, tr, id, v);
                        tr.Commit();
                        return id;
                    }
                    catch
                    {
                        tr.Rollback();
                        throw;
                    }
                }
            }
        }

        private void AltTabloyaEkle(OdbcConnection con, OdbcTransaction tr, int cihazId, CihazVerisi v)
        {
            switch (v.Tur)
            {
                case "Telefon":
                    Veritabani.Calistir(con, tr,
                        @"INSERT INTO ""Telefon"" (""cihazId"", ""imei"", ""isletimSistemi"")
                          VALUES (?, ?, ?)",
                        cihazId, v.Imei, v.TelefonOS);
                    break;

                case "DizustuBilgisayar":
                    Veritabani.Calistir(con, tr,
                        @"INSERT INTO ""DizustuBilgisayar"" (""cihazId"", ""ram"", ""islemciModeli"")
                          VALUES (?, ?, ?)",
                        cihazId, v.Ram, v.Islemci);
                    break;

                case "Tablet":
                    Veritabani.Calistir(con, tr,
                        @"INSERT INTO ""Tablet"" (""cihazId"", ""depolamaAlan"", ""isletimSistemi"")
                          VALUES (?, ?, ?)",
                        cihazId, v.Depolama, v.TabletOS);
                    break;

                default:
                    throw new Exception("Geçersiz cihaz türü!");
            }
        }

        private void CihazEkleBtn_Click(object sender, EventArgs e)
        {
            CihazVerisi v;
            if (!CihazFormunuOku(out v))
                return;

            try
            {
                int yeniId = CihazKaydet(v, null);
                MessageBox.Show("Cihaz başarıyla eklendi! Cihaz ID: " + yeniId);
                CihazFormTemizle();
                CihazaBagliListeleriYenile();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu seri numarası veya IMEI başka bir cihazda kayıtlı!",
                    "Tekrarlanan Kayıt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Hata("Cihaz eklenirken hata oluştu:", ex);
            }
        }

        private void CihazGuncelleBTn_Click(object sender, EventArgs e)
        {
            if (dgvCihaz.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen güncellenecek cihazı seçiniz!");
                return;
            }

            CihazVerisi v;
            if (!CihazFormunuOku(out v))
                return;

            int cihazId = Convert.ToInt32(dgvCihaz.SelectedRows[0].Cells["cihazId"].Value);

            try
            {
                CihazKaydet(v, cihazId);
                MessageBox.Show("Cihaz başarıyla güncellendi!");
                CihazFormTemizle();
                CihazaBagliListeleriYenile();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu seri numarası veya IMEI başka bir cihazda kayıtlı!",
                    "Tekrarlanan Kayıt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Hata("Cihaz güncellenirken hata oluştu:", ex);
            }
        }

        private void CihazSilBtn_Click(object sender, EventArgs e)
        {
            if (dgvCihaz.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen silinecek cihazı seçiniz!");
                return;
            }

            if (!Onayla("Seçili cihazı silmek istediğinize emin misiniz?", "Cihaz Silme"))
                return;

            int cihazId = Convert.ToInt32(dgvCihaz.SelectedRows[0].Cells["cihazId"].Value);

            try
            {
                if (Veritabani.Calistir(@"DELETE FROM ""Cihaz"" WHERE ""cihazId"" = ?", cihazId) > 0)
                    MessageBox.Show("Cihaz başarıyla silindi!");

                CihazFormTemizle();
                CihazaBagliListeleriYenile();
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.FkIhlali)
            {
                MessageBox.Show("Bu cihaz başka kayıtlarla (servis emri, randevu) ilişkili olduğu için silinemez!",
                    "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Hata("Cihaz silinirken hata oluştu:", ex);
            }
        }

        private void CihazTemizleBtn_Click(object sender, EventArgs e)
        {
            CihazFormTemizle();
        }

        private void CihazFormTemizle()
        {
            txtSeriNo.Clear();
            txtEkranBoyutu.Clear();

            cmbMusteri.SelectedIndex = -1;
            cmbMarka.SelectedIndex = -1;
            cmbModel.DataSource = null;

            dtpSatinAlma.Value = DateTime.Today;
            dtpSatinAlma.Checked = false;

            txtIMEI.Clear();
            txtTelefonOS.Clear();
            txtRAM.Clear();
            txtIslemci.Clear();
            txtDepolama.Clear();
            txtTabletOS.Clear();

            TurPaneliniGoster("");

            dgvCihaz.ClearSelection();
            dgvCihaz.CurrentCell = null;
        }

        private void dgvCihaz_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            int cihazId = Convert.ToInt32(dgvCihaz.Rows[e.RowIndex].Cells["cihazId"].Value);

            DataTable tablo;
            try
            {
                tablo = Veritabani.Getir(@"
                    SELECT
                        c.""musteriId"", c.""modelId"", c.""seriNo"", c.""satinAlmaTarihi"", c.""ekranBoyutu"",
                        m.""markaId"", m.""cihazTuru"",
                        t.""imei"", t.""isletimSistemi"" AS ""telefonOS"",
                        d.""ram"", d.""islemciModeli"",
                        tb.""depolamaAlan"", tb.""isletimSistemi"" AS ""tabletOS""
                    FROM ""Cihaz"" c
                    INNER JOIN ""Model"" m ON c.""modelId"" = m.""modelId""
                    LEFT JOIN ""Telefon"" t ON c.""cihazId"" = t.""cihazId""
                    LEFT JOIN ""DizustuBilgisayar"" d ON c.""cihazId"" = d.""cihazId""
                    LEFT JOIN ""Tablet"" tb ON c.""cihazId"" = tb.""cihazId""
                    WHERE c.""cihazId"" = ?", cihazId);
            }
            catch (Exception ex)
            {
                Hata("Cihaz bilgileri alınırken hata oluştu:", ex);
                return;
            }

            if (tablo.Rows.Count == 0)
                return;

            DataRow satir = tablo.Rows[0];

            txtSeriNo.Text = Convert.ToString(satir["seriNo"]);
            txtEkranBoyutu.Text = Convert.ToString(satir["ekranBoyutu"]);

            cmbMusteri.SelectedValue = Convert.ToInt32(satir["musteriId"]);
            cmbMarka.SelectedValue = Convert.ToInt32(satir["markaId"]);   
            cmbModel.SelectedValue = Convert.ToInt32(satir["modelId"]);

            if (satir["satinAlmaTarihi"] != DBNull.Value)
            {
                dtpSatinAlma.Value = Convert.ToDateTime(satir["satinAlmaTarihi"]);
                dtpSatinAlma.Checked = true;
            }
            else
            {
                dtpSatinAlma.Checked = false;
            }

            TurPaneliniGoster(satir["cihazTuru"].ToString());

            txtIMEI.Text = Convert.ToString(satir["imei"]);
            txtTelefonOS.Text = Convert.ToString(satir["telefonOS"]);
            txtRAM.Text = Convert.ToString(satir["ram"]);
            txtIslemci.Text = Convert.ToString(satir["islemciModeli"]);
            txtDepolama.Text = Convert.ToString(satir["depolamaAlan"]);
            txtTabletOS.Text = Convert.ToString(satir["tabletOS"]);
        }

        private void btnMarkaEkle_Click(object sender, EventArgs e)
        {
            string markaAdi = Interaction.InputBox("Marka adını giriniz:", "Yeni Marka Ekle").Trim();

            if (markaAdi == "")
            {
                MessageBox.Show("Marka adı boş bırakılamaz!");
                return;
            }

            try
            {
                Veritabani.Calistir(@"INSERT INTO ""Marka"" (""markaAdi"") VALUES (?)", markaAdi);
                MessageBox.Show("Marka başarıyla eklendi!");

                MarkalariComboDoldur();
                cmbMarka.SelectedIndex = cmbMarka.FindStringExact(markaAdi);   // yeni markayı seç
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu marka zaten kayıtlı!");
            }
            catch (Exception ex)
            {
                Hata("Marka eklenirken hata oluştu:", ex);
            }
        }

        private void btnModelEkle_Click(object sender, EventArgs e)
        {
            if (cmbMarka.SelectedValue == null || cmbMarka.SelectedValue is DataRowView)
            {
                MessageBox.Show("Önce bir marka seçiniz!");
                return;
            }

            int markaId = Convert.ToInt32(cmbMarka.SelectedValue);

            string modelAdi = Interaction.InputBox("Model adını giriniz:", "Yeni Model Ekle").Trim();
            if (modelAdi == "")
            {
                MessageBox.Show("Model adı boş bırakılamaz!");
                return;
            }

            string cihazTuru = Interaction.InputBox(
                "Cihaz türünü giriniz:\n\nTelefon\nDizustuBilgisayar\nTablet",
                "Cihaz Türü").Trim();

            if (cihazTuru != "Telefon" && cihazTuru != "DizustuBilgisayar" && cihazTuru != "Tablet")
            {
                MessageBox.Show("Geçersiz cihaz türü!\nTelefon, DizustuBilgisayar veya Tablet giriniz.");
                return;
            }

            try
            {
                int modelId = Convert.ToInt32(Veritabani.Skaler(
                    @"INSERT INTO ""Model"" (""markaId"", ""modelAdi"", ""cihazTuru"")
                      VALUES (?, ?, ?)
                      RETURNING ""modelId""",
                    markaId, modelAdi, cihazTuru));

                MessageBox.Show("Model başarıyla eklendi!");

                ModelleriComboDoldur();
                cmbModel.SelectedValue = modelId;  
            }
            catch (OdbcException ex) when (Veritabani.SqlDurumu(ex) == Veritabani.TekilIhlali)
            {
                MessageBox.Show("Bu marka için bu model zaten kayıtlı!");
            }
            catch (Exception ex)
            {
                Hata("Model eklenirken hata oluştu:", ex);
            }
        }
    }
}
