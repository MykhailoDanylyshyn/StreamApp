using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ServerApp
{
    public partial class Form1 : Form
    {
        private Socket listener;
        private readonly SynchronizationContext uiContext;

        public Form1()
        {
            InitializeComponent();

            uiContext = SynchronizationContext.Current;

            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;

            StartServer();
        }



        private async void StartServer()
        {
            await Task.Run(() =>
            {
                try
                {
                    listener = new Socket(
                        AddressFamily.InterNetwork,
                        SocketType.Stream,
                        ProtocolType.Tcp);

                    listener.Bind(new IPEndPoint(IPAddress.Any, 49152));

                    listener.Listen(5);

                    uiContext.Post(_ =>
                    {
                        MessageBox.Show("Сервер очікує підключення...");
                    }, null);

                    while (true)
                    {
                        Socket client = listener.Accept();

                        uiContext.Post(_ =>
                        {
                            MessageBox.Show("Клієнт підключився");
                        }, null);

                        Task.Run(() => ReceiveScreen(client));
                    }
                }
                catch (Exception ex)
                {
                    uiContext.Post(_ =>
                    {
                        MessageBox.Show(
                            $"Помилка сервера:\n\n{ex.Message}\n\n{ex.StackTrace}",
                            "Помилка",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }, null);
                }
            });
        }

        private void ReceiveScreen(Socket socket)
        {
            try
            {
                while (true)
                {
                    byte[] lengthBuffer = new byte[4];
                    ReceiveAll(socket, lengthBuffer, 4);

                    int length = BitConverter.ToInt32(lengthBuffer, 0);

                    byte[] imageBuffer = new byte[length];
                    ReceiveAll(socket, imageBuffer, length);

                    using MemoryStream ms = new MemoryStream(imageBuffer);
                    using Bitmap bmp = new Bitmap(ms);

                    uiContext.Post(_ =>
                    {
                        pictureBox1.Image?.Dispose();
                        pictureBox1.Image = new Bitmap(bmp);
                    }, null);
                }
            }
            catch (Exception ex)
            {
                uiContext.Post(_ =>
                {
                    MessageBox.Show(
                        $"Клієнт відключився або виникла помилка:\n\n{ex.Message}",
                        "Помилка",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }, null);

                try
                {
                    socket.Shutdown(SocketShutdown.Both);
                }
                catch
                {
                }

                socket.Close();
            }
        }

        private void ReceiveAll(Socket socket, byte[] buffer, int length)
        {
            int received = 0;

            while (received < length)
            {
                int bytes = socket.Receive(
                    buffer,
                    received,
                    length - received,
                    SocketFlags.None);

                if (bytes == 0)
                    throw new Exception("Клієнт відключився");

                received += bytes;
            }
        }
    }
}