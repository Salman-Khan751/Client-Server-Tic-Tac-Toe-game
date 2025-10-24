using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace UnifiedClient
{
    public partial class Form1 : Form
    {
        private TcpClient client;
        private StreamReader reader;
        private StreamWriter writer;
        private string playerName;
        private string playerSymbol;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                playerName = txtName.Text.Trim();
                if (string.IsNullOrEmpty(playerName))
                {
                    MessageBox.Show("Name cannot be empty.");
                    return;
                }

                client = new TcpClient("127.0.0.1", 8080);
                NetworkStream stream = client.GetStream();
                reader = new StreamReader(stream);
                writer = new StreamWriter(stream) { AutoFlush = true };

                writer.WriteLine(playerName);
                btnConnect.Enabled = false;
                txtName.Enabled = false;
                btnPlay.Enabled = true;

                Thread listenerThread = new Thread(ListenToServer) { IsBackground = true };
                listenerThread.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error connecting to server: {ex.Message}");
            }
        }

        private void btnPlay_Click(object sender, EventArgs e)
        {
            writer.WriteLine("/play");
        }

        private void btnSendMessage_Click(object sender, EventArgs e)
        {
            string message = txtMessage.Text.Trim();
            if (!string.IsNullOrEmpty(message))
            {
                writer.WriteLine(message);
                txtMessage.Clear();
            }
        }

        private void ListenToServer()
        {
            try
            {
                while (true)
                {
                    string message = reader.ReadLine();
                    if (message == null) break;

                    if (message.StartsWith("You are Player"))
                    {
                        playerSymbol = message.EndsWith("X") ? "X" : "O";
                        AppendLog(message);
                    }
                    else if (message.StartsWith("Board:"))
                    {
                        string[] boardState = message.Substring(6).Split(',');
                        UpdateBoard(boardState);
                    }
                    else if (message.StartsWith("Clients:"))
                    {
                        string[] clients = message.Substring(8).Split(',');
                        UpdateClientList(clients);
                    }
                    else if (message == "Game has been reset due to player disconnection.")
                    {
                        AppendLog(message);
                        ResetBoard();
                    }
                    else
                    {
                        AppendLog(message);
                    }
                }
            }
            catch (Exception)
            {
                AppendLog("Disconnected from server.");
            }
            finally
            {
                Disconnect();
            }
        }

        private void UpdateClientList(string[] clients)
        {
            Invoke((MethodInvoker)delegate
            {
                lstClients.Items.Clear();
                foreach (var client in clients)
                {
                    lstClients.Items.Add(client);
                }
            });
        }

        private void UpdateBoard(string[] boardState)
        {
            Invoke((MethodInvoker)delegate
            {
                for (int i = 0; i < 9; i++)
                {
                    Button btn = (Button)Controls[$"btn{i}"];
                    btn.Text = boardState[i];
                    btn.Enabled = boardState[i] == i.ToString() && playerSymbol != null;
                }
            });
        }

        private void ResetBoard()
        {
            Invoke((MethodInvoker)delegate
            {
                for (int i = 0; i < 9; i++)
                {
                    Button btn = (Button)Controls[$"btn{i}"];
                    btn.Text = i.ToString();
                    btn.Enabled = false;
                }
                playerSymbol = null;
            });
        }

        private void AppendLog(string message)
        {
            Invoke((MethodInvoker)delegate
            {
                txtLog.AppendText(message + Environment.NewLine);
            });
        }

        private void btnMove_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            int move = int.Parse(btn.Name.Substring(3));
            writer.WriteLine($"/move {move}");
        }

        private void Disconnect()
        {
            writer?.Close();
            reader?.Close();
            client?.Close();

            Invoke((MethodInvoker)delegate
            {
                AppendLog("Disconnected from the server.");
                ResetUI();
            });
        }

        private void ResetUI()
        {
            btnConnect.Enabled = true;
            txtName.Enabled = true;
            btnPlay.Enabled = false;
            ResetBoard();
            lstClients.Items.Clear();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }

        private void btnDirectMessage_Click(object sender, EventArgs e)
        {
            string selectedClient = lstClients.SelectedItem?.ToString();
            string message = txtMessage.Text.Trim();

            if (string.IsNullOrEmpty(selectedClient))
            {
                MessageBox.Show("Please select a client.");
                return;
            }

           else if (string.IsNullOrEmpty(message))
            {
                MessageBox.Show("Message cannot be empty.");
                return;
            }

            writer.WriteLine($"/msg {selectedClient} {message}");
            txtMessage.Clear();
        }

        private void InitializeComponent()
        {
            this.txtName = new System.Windows.Forms.TextBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.txtLog = new System.Windows.Forms.TextBox();
            this.txtMessage = new System.Windows.Forms.TextBox();
            this.btnSendMessage = new System.Windows.Forms.Button();
            this.btnPlay = new System.Windows.Forms.Button();
            this.lstClients = new System.Windows.Forms.ListBox();
            this.btnDirectMessage = new System.Windows.Forms.Button();

            for (int i = 0; i < 9; i++)
            {
                var btn = new System.Windows.Forms.Button();
                btn.Name = $"btn{i}";
                btn.Size = new System.Drawing.Size(50, 50);
                btn.Location = new System.Drawing.Point(350 + (i % 3) * 60, 50 + (i / 3) * 60);
                btn.Click += new System.EventHandler(this.btnMove_Click);
                this.Controls.Add(btn);
            }
            this.SuspendLayout();

            // txtName
            this.txtName.Location = new System.Drawing.Point(12, 12);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(150, 23);

            // btnConnect
            this.btnConnect.Location = new System.Drawing.Point(170, 10);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(75, 25);
            this.btnConnect.Text = "Connect";
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);

            // txtLog
            this.txtLog.Location = new System.Drawing.Point(12, 50);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(300, 200);

            // txtMessage
            this.txtMessage.Location = new System.Drawing.Point(12, 260);
            this.txtMessage.Name = "txtMessage";
            this.txtMessage.Size = new System.Drawing.Size(220, 23);

            // btnSendMessage
            this.btnSendMessage.Location = new System.Drawing.Point(240, 260);
            this.btnSendMessage.Name = "btnSendMessage";
            this.btnSendMessage.Size = new System.Drawing.Size(75, 25);
            this.btnSendMessage.Text = "Send";
            this.btnSendMessage.Click += new System.EventHandler(this.btnSendMessage_Click);

            // btnPlay
            this.btnPlay.Location = new System.Drawing.Point(260, 10);
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(75, 25);
            this.btnPlay.Text = "Play";
            this.btnPlay.Enabled = false;
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);

            // lstClients
            this.lstClients.Location = new System.Drawing.Point(320, 300);
            this.lstClients.Name = "lstClients";
            this.lstClients.Size = new System.Drawing.Size(180, 100);

            // btnDirectMessage
            this.btnDirectMessage.Location = new System.Drawing.Point(320, 260);
            this.btnDirectMessage.Name = "btnDirectMessage";
            this.btnDirectMessage.Size = new System.Drawing.Size(75, 25);
            this.btnDirectMessage.Text = "Send To";
            this.btnDirectMessage.Click += new System.EventHandler(this.btnDirectMessage_Click);

            // Form1
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(550, 450);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.btnConnect);
            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.txtMessage);
            this.Controls.Add(this.btnSendMessage);
            this.Controls.Add(this.btnPlay);
            this.Controls.Add(this.lstClients);
            this.Controls.Add(this.btnDirectMessage);
            this.Name = "Form1";
            this.Text = "Unified Client";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.TextBox txtMessage;
        private System.Windows.Forms.Button btnSendMessage;
        private System.Windows.Forms.Button btnPlay;
        private System.Windows.Forms.ListBox lstClients;
        private System.Windows.Forms.Button btnDirectMessage;
    }
}
