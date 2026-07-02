using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientApp
{
    public partial class Form1 : Form
    {
        private Socket client;
        private bool streaming = false;

        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                client = new Socket(
                    AddressFamily.InterNetwork,
                    SocketType.Stream,
                    ProtocolType.Tcp);

                client.Connect(new IPEndPoint(
                    IPAddress.Parse(textBox1.Text),
                    49152));

                MessageBox.Show("Підключення успішне.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (client == null || !client.Connected)
            {
                MessageBox.Show("Спочатку підключіться до сервера.");
                return;
            }

            if (streaming)
                return;

            streaming = true;

            Task.Run(() =>
            {
                while (streaming)
                {
                    try
                    {
                        SendScreen();
                        Thread.Sleep(30); 
                    }
                    catch
                    {
                        streaming = false;
                        break;
                    }
                }
            });
        }
        private void button3_Click(object sender, EventArgs e)
        {
            streaming = false;

            try
            {
                if (client != null)
                {
                    client.Shutdown(SocketShutdown.Both);
                    client.Close();
                }
            }
            catch
            {
            }

            MessageBox.Show("Сеанс завершено.");
        }

        private void SendScreen()
        {
            int width = Screen.PrimaryScreen.Bounds.Width;
            int height = Screen.PrimaryScreen.Bounds.Height;

            using Bitmap screen = new Bitmap(width, height);

            using (Graphics g = Graphics.FromImage(screen))
            {
                g.CopyFromScreen(
                    0,
                    0,
                    0,
                    0,
                    new Size(width, height));
            }

            using MemoryStream ms = new MemoryStream();

            ImageCodecInfo jpgEncoder = GetEncoder(ImageFormat.Jpeg);

            EncoderParameters encoderParameters = new EncoderParameters(1);
            encoderParameters.Param[0] =
                new EncoderParameter(
                    System.Drawing.Imaging.Encoder.Quality,
                    40L);

            screen.Save(ms, jpgEncoder, encoderParameters);

            byte[] imageBytes = ms.ToArray();

            SendAll(client, BitConverter.GetBytes(imageBytes.Length));
            SendAll(client, imageBytes);
        }

        private void SendAll(Socket socket, byte[] data)
        {
            int sent = 0;

            while (sent < data.Length)
            {
                sent += socket.Send(
                    data,
                    sent,
                    data.Length - sent,
                    SocketFlags.None);
            }
        }

        private ImageCodecInfo GetEncoder(ImageFormat format)
        {
            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageDecoders())
            {
                if (codec.FormatID == format.Guid)
                    return codec;
            }

            return null;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            streaming = false;

            try
            {
                if (client != null)
                {
                    client.Shutdown(SocketShutdown.Both);
                    client.Close();
                }
            }
            catch
            {
            }
        }
    }
}