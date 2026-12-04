using System;
using System.Data;
using System.Data.Odbc;

namespace teknikServis.Data
{
    /// <summary>
    /// Uygulamadaki tüm veritabanı işlemleri bu sınıftan geçer.
    /// Her çağrı kendi bağlantısını açar, işi bitirince kapatır (using).
    /// ODBC'de parametreler "?" ile gösterilir ve SIRAYLA eşleşir; isimleri önemli değildir.
    /// </summary>
    public static class Veritabani
    {
        private const string BaglantiMetni = "DSN=teknikServis;";

        // PostgreSQL hata kodları (SQLState)
        public const string FkIhlali = "23503";     // foreign key ihlali
        public const string TekilIhlali = "23505";  // UNIQUE / PRIMARY KEY ihlali
        public const string CheckIhlali = "23514";  // CHECK kısıtı ihlali

        public static OdbcConnection BaglantiAl()
        {
            return new OdbcConnection(BaglantiMetni);
        }

        // ---------- SELECT: sonuç tablosu döndürür ----------
        public static DataTable Getir(string sorgu, params object[] degerler)
        {
            using (OdbcConnection con = BaglantiAl())
            using (OdbcCommand cmd = KomutOlustur(con, null, sorgu, degerler))
            using (OdbcDataAdapter adapter = new OdbcDataAdapter(cmd))
            {
                DataTable tablo = new DataTable();
                adapter.Fill(tablo);   // Fill, bağlantıyı kendisi açıp kapatır
                return tablo;
            }
        }

        // ---------- INSERT / UPDATE / DELETE / CALL ----------
        public static int Calistir(string sorgu, params object[] degerler)
        {
            using (OdbcConnection con = BaglantiAl())
            {
                con.Open();
                return Calistir(con, null, sorgu, degerler);
            }
        }

        // Transaction içinde çalışan sürüm (aynı bağlantıyı dışarıdan alır)
        public static int Calistir(OdbcConnection con, OdbcTransaction tr, string sorgu, params object[] degerler)
        {
            using (OdbcCommand cmd = KomutOlustur(con, tr, sorgu, degerler))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        // ---------- Tek değer döndüren sorgu (SELECT fonksiyon(...), RETURNING ...) ----------
        public static object Skaler(string sorgu, params object[] degerler)
        {
            using (OdbcConnection con = BaglantiAl())
            {
                con.Open();
                return Skaler(con, null, sorgu, degerler);
            }
        }

        public static object Skaler(OdbcConnection con, OdbcTransaction tr, string sorgu, params object[] degerler)
        {
            using (OdbcCommand cmd = KomutOlustur(con, tr, sorgu, degerler))
            {
                return cmd.ExecuteScalar();
            }
        }

        // ---------- Hata kodunu okur ----------
        public static string SqlDurumu(Exception ex)
        {
            OdbcException odbcHata = ex as OdbcException;
            if (odbcHata != null && odbcHata.Errors.Count > 0)
                return odbcHata.Errors[0].SQLState;
            return "";
        }

        // ---------- Parametreleri sırayla ekler ----------
        private static OdbcCommand KomutOlustur(OdbcConnection con, OdbcTransaction tr,
                                                string sorgu, object[] degerler)
        {
            OdbcCommand cmd = new OdbcCommand(sorgu, con, tr);

            for (int i = 0; i < degerler.Length; i++)
            {
                object deger = degerler[i] ?? DBNull.Value;   // null -> SQL NULL
                OdbcParameter p;

                if (deger is decimal)
                {
                    // ODBC'de ölçek verilmezse ondalık kısım kaybolabilir; bu yüzden açıkça belirtiyoruz.
                    p = new OdbcParameter("p" + i, OdbcType.Decimal);
                    p.Precision = 18;
                    p.Scale = 2;
                    p.Value = deger;
                }
                else
                {
                    p = new OdbcParameter("p" + i, deger);
                }

                cmd.Parameters.Add(p);
            }
            return cmd;
        }
    }
}
