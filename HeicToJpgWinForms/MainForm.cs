using ImageMagick;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HeicToJpgWinForms
{
    public sealed class MainForm : Form
    {
        Button btnSelect = new() { Text = "HEIC Seç" };
        Button btnOut = new() { Text = "Çıktı Klasörü" };
        Button btnConvert = new() { Text = "Dönüştür" };

        NumericUpDown numPercent = new() { Minimum = 1, Maximum = 100, Value = 50 };
        NumericUpDown numQuality = new() { Minimum = 1, Maximum = 100, Value = 85 };

        CheckBox chk1920 = new() { Text = "Genişlik 1920px'e düşür (oran koru)", Checked = true };

        TextBox txtOut = new() { ReadOnly = true, Dock = DockStyle.Top };
        ListBox lstFiles = new() { Dock = DockStyle.Fill };

        ProgressBar bar = new() { Dock = DockStyle.Bottom };
        Label lbl = new() { Dock = DockStyle.Bottom };

        List<string> files = new();

        public MainForm()
        {
            Text = "HEIC → JPG Toplu Dönüştürücü (FINAL)";
            Width = 800;
            Height = 550;

            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 120 };

            panel.Controls.Add(btnSelect);
            panel.Controls.Add(btnOut);
            panel.Controls.Add(new Label { Text = " % " });
            panel.Controls.Add(numPercent);
            panel.Controls.Add(new Label { Text = " Kalite " });
            panel.Controls.Add(numQuality);
            panel.Controls.Add(chk1920);
            panel.Controls.Add(btnConvert);

            Controls.Add(lstFiles);
            Controls.Add(txtOut);
            Controls.Add(panel);
            Controls.Add(lbl);
            Controls.Add(bar);

            btnSelect.Click += (_, __) => SelectFiles();
            btnOut.Click += (_, __) => SelectOut();
            btnConvert.Click += async (_, __) => await ConvertAsync();
        }

        void SelectFiles()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "HEIC (*.heic;*.heif)|*.heic;*.heif",
                Multiselect = true
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            files = ofd.FileNames.ToList();
            lstFiles.Items.Clear();
            files.ForEach(f => lstFiles.Items.Add(f));
            lbl.Text = $"{files.Count} dosya seçildi";
        }

        void SelectOut()
        {
            using var fbd = new FolderBrowserDialog();
            if (fbd.ShowDialog() != DialogResult.OK) return;
            txtOut.Text = fbd.SelectedPath;
        }

        async Task ConvertAsync()
        {
            if (files.Count == 0 || !Directory.Exists(txtOut.Text)) return;

            bar.Maximum = files.Count;
            bar.Value = 0;

            await Task.Run(() =>
            {
                Parallel.ForEach(
                    files,
                    new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) },
                    file =>
                    {
                        ConvertOne(file, txtOut.Text);
                        Invoke(() => bar.Value++);
                    });
            });

            MessageBox.Show("Dönüştürme tamamlandı");
        }

        void ConvertOne(string heic, string outDir)
        {
            using var img = new MagickImage(heic);
            img.AutoOrient();

            if (chk1920.Checked && img.Width > 1920u)
            {
                uint newHeight = (uint)(img.Height * 1920u / img.Width);
                img.Resize(1920u, newHeight);
            }
            else
            {
                uint w = (uint)Math.Max(1, (int)(img.Width * numPercent.Value / 100));
                uint h = (uint)Math.Max(1, (int)(img.Height * numPercent.Value / 100));
                img.Resize(w, h);
            }

            img.Format = MagickFormat.Jpeg;
            img.Quality = (uint)Math.Clamp((int)numQuality.Value, 1, 100);

            string outPath = Path.Combine(
                outDir,
                Path.GetFileNameWithoutExtension(heic) + ".jpg");

            img.Write(outPath);
        }
    }
}
