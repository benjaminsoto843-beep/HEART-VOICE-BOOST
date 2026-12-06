using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace HeartVoiceBoost;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    private readonly MMDeviceEnumerator enumerator = new();
    private readonly ComboBox sourceBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 390 };
    private readonly ComboBox outputBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 390 };
    private readonly TrackBar gainBar = new() { Minimum = 0, Maximum = 200, Value = 100, TickFrequency = 25, Width = 330 };
    private readonly TrackBar bassBar = new() { Minimum = -6, Maximum = 6, Value = 0, TickFrequency = 2, Width = 330 };
    private readonly TrackBar clarityBar = new() { Minimum = -4, Maximum = 8, Value = 2, TickFrequency = 2, Width = 330 };
    private readonly Label gainLabel = new();
    private readonly Label bassLabel = new();
    private readonly Label clarityLabel = new();
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.DarkSlateGray };
    private readonly Button startButton = new() { Text = "Iniciar transmisión", AutoSize = true };
    private readonly Button stopButton = new() { Text = "Detener", AutoSize = true, Enabled = false };

    private WasapiLoopbackCapture? capture;
    private WasapiOut? output;
    private BufferedWaveProvider? buffer;
    private readonly object audioLock = new();
    private float[] lowState = Array.Empty<float>();
    private bool running;
    // Audio callback reads these snapshots; it must never access WinForms controls.
    private volatile int gainPercent = 100;
    private volatile int bassDbValue = 0;
    private volatile int clarityDbValue = 2;

    public MainForm()
    {
        Text = "HEART VOICE BOOST — transmisión limpia";
        Width = 570;
        Height = 650;
        MinimumSize = new Size(570, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(247, 248, 250);
        BuildUi();
        RefreshDevices();
        FormClosing += (_, _) => StopAudio();
    }

    private void BuildUi()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(18),
            ColumnCount = 1, RowCount = 0, AutoScroll = true
        };
        Controls.Add(panel);

        void Add(Control c, int pad = 7)
        {
            c.Margin = new Padding(0, 0, 0, pad);
            c.Dock = c is Label ? DockStyle.Fill : c.Dock;
            panel.Controls.Add(c);
        }

        var title = new Label
        {
            Text = "HEART VOICE BOOST", Font = new Font("Segoe UI", 19, FontStyle.Bold),
            ForeColor = Color.FromArgb(35, 45, 60), AutoSize = true
        };
        Add(title, 1);
        Add(new Label { Text = "Procesa una copia del audio para enviarla a Virtual Droid.", AutoSize = true, ForeColor = Color.DimGray });

        Add(new Label { Text = "1. DISPOSITIVO QUE REPRODUCE TU MÚSICA", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true });
        sourceBox.Dock = DockStyle.Fill; Add(sourceBox, 4);

        Add(new Label { Text = "2. DISPOSITIVO DE SALIDA (elige CABLE Input)", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true });
        outputBox.Dock = DockStyle.Fill; Add(outputBox, 4);

        var refresh = new Button { Text = "Actualizar dispositivos", AutoSize = true };
        refresh.Click += (_, _) => RefreshDevices();
        Add(refresh, 12);

        Add(new Label { Text = "POTENCIA DE TRANSMISIÓN", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true });
        gainBar.Dock = DockStyle.Fill; Add(gainBar, 0);
        gainLabel.Text = "100%"; Add(gainLabel, 10);
        gainBar.ValueChanged += (_, _) => { gainPercent = gainBar.Value; gainLabel.Text = $"{gainBar.Value}%"; };

        Add(new Label { Text = "GRAVES", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true });
        bassBar.Dock = DockStyle.Fill; Add(bassBar, 0);
        bassLabel.Text = "0 dB"; Add(bassLabel, 10);
        bassBar.ValueChanged += (_, _) => { bassDbValue = bassBar.Value; bassLabel.Text = $"{bassBar.Value:+#;-#;0} dB"; };

        Add(new Label { Text = "CLARIDAD / PRESENCIA", Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true });
        clarityBar.Dock = DockStyle.Fill; Add(clarityBar, 0);
        clarityLabel.Text = "+2 dB"; Add(clarityLabel, 10);
        clarityBar.ValueChanged += (_, _) => { clarityDbValue = clarityBar.Value; clarityLabel.Text = $"{clarityBar.Value:+#;-#;0} dB"; };

        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        startButton.Click += (_, _) => StartAudio();
        stopButton.Click += (_, _) => StopAudio();
        buttons.Controls.Add(startButton);
        buttons.Controls.Add(stopButton);
        Add(buttons, 12);

        status.Text = "Detenido. La escucha personal permanece directa por tus auriculares.";
        Add(status, 12);

        var note = new Label
        {
            AutoSize = true, MaximumSize = new Size(500, 0),
            Text = "IMPORTANTE: selecciona como fuente un dispositivo que contenga SOLO la música. Si capturas los mismos auriculares donde suena Virtual Droid, también podrías retransmitir el audio del juego y crear eco. En Virtual Droid, el micrófono de destino será CABLE Output. No cambies tu configuración actual hasta probarlo.",
            ForeColor = Color.FromArgb(130, 75, 25)
        };
        Add(note, 8);
    }

    private void RefreshDevices()
    {
        try
        {
            var oldSource = sourceBox.SelectedItem as MMDevice;
            var oldOutput = outputBox.SelectedItem as MMDevice;
            sourceBox.Items.Clear();
            outputBox.Items.Clear();
            var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();
            foreach (var d in devices)
            {
                sourceBox.Items.Add(d);
                outputBox.Items.Add(d);
            }
            sourceBox.DisplayMember = "FriendlyName";
            outputBox.DisplayMember = "FriendlyName";

            if (oldSource != null)
                sourceBox.SelectedItem = devices.FirstOrDefault(d => d.ID == oldSource.ID);
            if (sourceBox.SelectedIndex < 0 && devices.Count > 0)
                sourceBox.SelectedIndex = Math.Max(0, devices.FindIndex(d => d.FriendlyName.Contains("Head", StringComparison.OrdinalIgnoreCase)));

            if (oldOutput != null)
                outputBox.SelectedItem = devices.FirstOrDefault(d => d.ID == oldOutput.ID);
            if (outputBox.SelectedIndex < 0)
            {
                int cable = devices.FindIndex(d => d.FriendlyName.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase));
                if (cable >= 0) outputBox.SelectedIndex = cable;
                else if (devices.Count > 0) outputBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex) { MessageBox.Show("No pude enumerar los dispositivos: " + ex.Message); }
    }

    private void StartAudio()
    {
        if (running) return;
        if (sourceBox.SelectedItem is not MMDevice src || outputBox.SelectedItem is not MMDevice dst)
        {
            MessageBox.Show("Selecciona un dispositivo de origen y uno de salida.");
            return;
        }
        if (src.ID == dst.ID)
        {
            MessageBox.Show("El origen y la salida no pueden ser el mismo dispositivo. Elige CABLE Input como salida.");
            return;
        }

        try
        {
            capture = new WasapiLoopbackCapture(src);
            buffer = new BufferedWaveProvider(capture.WaveFormat)
            {
                DiscardOnBufferOverflow = true,
                BufferDuration = TimeSpan.FromMilliseconds(1200),
                ReadFully = true
            };
            output = new WasapiOut(dst, AudioClientShareMode.Shared, true, 100);
            output.Init(buffer);
            int channels = Math.Max(1, capture.WaveFormat.Channels);
            lowState = new float[channels];

            capture.DataAvailable += OnDataAvailable;
            capture.RecordingStopped += (_, e) =>
            {
                if (e.Exception != null && !IsDisposed && IsHandleCreated)
                {
                    try { BeginInvoke(new Action(() => status.Text = "Captura detenida: " + e.Exception.Message)); }
                    catch (InvalidOperationException) { }
                }
            };
            output.Play();
            capture.StartRecording();
            running = true;
            startButton.Enabled = false;
            stopButton.Enabled = true;
            status.Text = $"Transmitiendo: {src.FriendlyName} → {dst.FriendlyName}";
        }
        catch (Exception ex)
        {
            StopAudio();
            MessageBox.Show("No se pudo iniciar el audio. Prueba otra salida o revisa VB-CABLE.\n\n" + ex.Message,
                "HEART VOICE BOOST", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (buffer == null || capture == null || e.BytesRecorded <= 0) return;
        var bytes = new byte[e.BytesRecorded];
        Buffer.BlockCopy(e.Buffer, 0, bytes, 0, e.BytesRecorded);
        ProcessAudio(bytes, capture.WaveFormat);
        try { buffer.AddSamples(bytes, 0, bytes.Length); } catch { }
    }

    private void ProcessAudio(byte[] data, WaveFormat format)
    {
        // Loopback on Windows is normally 32-bit IEEE float. PCM16 is also supported.
        int channels = Math.Max(1, format.Channels);
        float gain = gainPercent / 100f;
        float bassDb = bassDbValue;
        float clarityDb = clarityDbValue;
        float bass = MathF.Pow(10f, bassDb / 20f) - 1f;
        float treble = MathF.Pow(10f, clarityDb / 20f) - 1f;
        float alpha = 0.075f; // low-frequency split
        float ceiling = 0.94f;

        lock (audioLock)
        {
            if (format.Encoding == WaveFormatEncoding.IeeeFloat && format.BitsPerSample == 32)
            {
                int samples = data.Length / 4;
                for (int i = 0; i < samples; i++)
                {
                    int ch = i % channels;
                    float x = BitConverter.ToSingle(data, i * 4);
                    if (!float.IsFinite(x)) x = 0;
                    lowState[ch] += alpha * (x - lowState[ch]);
                    float high = x - lowState[ch];
                    float y = (lowState[ch] * (1f + bass) + high * (1f + treble)) * gain;
                    float a = MathF.Abs(y);
                    if (a > ceiling) y = MathF.Sign(y) * (ceiling + (a - ceiling) * 0.12f);
                    y = Math.Clamp(y, -0.999f, 0.999f);
                    Buffer.BlockCopy(BitConverter.GetBytes(y), 0, data, i * 4, 4);
                }
            }
            else if (format.Encoding == WaveFormatEncoding.Pcm && format.BitsPerSample == 16)
            {
                int samples = data.Length / 2;
                for (int i = 0; i < samples; i++)
                {
                    int ch = i % channels;
                    short raw = BitConverter.ToInt16(data, i * 2);
                    float x = raw / 32768f;
                    lowState[ch] += alpha * (x - lowState[ch]);
                    float y = (lowState[ch] * (1f + bass) + (x - lowState[ch]) * (1f + treble)) * gain;
                    float a = MathF.Abs(y);
                    if (a > ceiling) y = MathF.Sign(y) * (ceiling + (a - ceiling) * 0.12f);
                    short result = (short)Math.Clamp((int)(Math.Clamp(y, -0.999f, 0.999f) * 32767f), short.MinValue, short.MaxValue);
                    Buffer.BlockCopy(BitConverter.GetBytes(result), 0, data, i * 2, 2);
                }
            }
            // Unknown formats are passed through unchanged rather than corrupted.
        }
    }

    private void StopAudio()
    {
        try { capture?.StopRecording(); } catch { }
        try { output?.Stop(); } catch { }
        capture?.Dispose(); capture = null;
        output?.Dispose(); output = null;
        buffer = null;
        running = false;
        if (!IsDisposed)
        {
            startButton.Enabled = true;
            stopButton.Enabled = false;
            status.Text = "Detenido. Tu audio personal sigue directo por los auriculares.";
        }
    }
}
