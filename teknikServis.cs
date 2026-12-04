using System;
using System.Windows.Forms;

namespace teknikServis
{
    public partial class teknikServis : Form
    {
        public teknikServis()
        {
            InitializeComponent();

            MusteriSekmesiniHazirla();
            CihazSekmesiniHazirla();
            ServisSekmesiniHazirla();
            RandevuSekmesiniHazirla();
            TamirSekmesiniHazirla();
            StokSekmesiniHazirla();
        }
    }
}