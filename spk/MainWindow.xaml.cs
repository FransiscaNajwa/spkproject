using ScottPlot;
using ScottPlot.WPF;
using System;
using System.IO.Ports;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace spk
{
    public partial class MainWindow : Window
    {
        private SerialPort? serial;

        double[] rpmData = new double[500];
        double[] pwmData = new double[500];
        int index = 0;

        DispatcherTimer timer = new DispatcherTimer();

        ScottPlot.Plottables.Signal rpmPlot;
        ScottPlot.Plottables.Signal pwmPlot;

        double lastRpm = 0;
        double lastPwm = 0;

        public MainWindow()
        {
            InitializeComponent();

            cmbPorts.ItemsSource = SerialPort.GetPortNames();
            if (cmbPorts.Items.Count > 0)
                cmbPorts.SelectedIndex = 0;


            // SCOTTPLOT INIT
            rpmPlot = plot.Plot.Add.Signal(rpmData);
            pwmPlot = plot.Plot.Add.Signal(pwmData);

            rpmPlot.LegendText = "RPM";
            pwmPlot.LegendText = "PWM";

            plot.Plot.Legend.IsVisible = true;

            // 🔥 Tambahkan ini
            plot.Plot.XLabel("RPM");
            plot.Plot.YLabel("PWM");

            // timer untuk refresh grafik
            timer.Interval = TimeSpan.FromMilliseconds(40);
            timer.Tick += (s, e) => plot.Refresh();
            timer.Start();
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (serial == null || !serial.IsOpen)
            {
                try
                {
                    serial = new SerialPort(cmbPorts.Text, int.Parse(txtBaud.Text));
                    serial.DataReceived += Serial_DataReceived;
                    serial.Open();

                    btnConnect.Content = "Disconnect";
                    txtLog.AppendText("Connected.\n");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
            else
            {
                try { serial.Close(); } catch { }

                btnConnect.Content = "Connect";
                txtLog.AppendText("Disconnected.\n");
            }
        }

        private void Serial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            string line;
            try
            {
                line = serial!.ReadLine().Trim();
            }
            catch { return; }

            if (!line.Contains(",")) return;
            var parts = line.Split(',');
            if (parts.Length < 2) return;

            if (!double.TryParse(parts[0], out lastRpm)) return;
            if (!double.TryParse(parts[1], out lastPwm)) return;

            Dispatcher.Invoke(() =>
            {
                lblRPM.Text = $"RPM: {lastRpm:F0}";
                lblPWM.Text = $"PWM: {lastPwm:F0}";

                txtLog.AppendText(line + "\n");
                txtLog.ScrollToEnd();

                rpmData[index] = lastRpm;
                pwmData[index] = lastPwm;

                index = (index + 1) % rpmData.Length;

                rpmPlot.MaxRenderIndex = index;
                pwmPlot.MaxRenderIndex = index;

                plot.Plot.Axes.AutoScale();
                plot.Refresh();
            });
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
            if (serial != null && serial.IsOpen)
            {
                serial.WriteLine("ON");
                lblStatus.Text = "Motor RUNNING";
                lblStatus.Foreground = Brushes.Green;
                txtLog.AppendText("Motor ON\n");
            }
            else
            {
                MessageBox.Show("Serial belum connect!");
            }
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (serial != null && serial.IsOpen)
            {
                serial.WriteLine("STOP");
                lblStatus.Text = "Motor STOPPED";
                lblStatus.Foreground = Brushes.Red;
                txtLog.AppendText("Motor STOP\n");
            }
            else
            {
                MessageBox.Show("Serial belum connect!");
            }
        }

        private void btnRefreshPorts_Click(object sender, RoutedEventArgs e)
        {
            cmbPorts.ItemsSource = SerialPort.GetPortNames();
            if (cmbPorts.Items.Count > 0)
                cmbPorts.SelectedIndex = 0;

            txtLog.AppendText("COM list refreshed.\n");
        }
    }
}
