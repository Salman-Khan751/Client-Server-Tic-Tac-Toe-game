using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class UnifiedServer
{
    static ConcurrentDictionary<string, TcpClient> clients = new ConcurrentDictionary<string, TcpClient>();
    static string[] board = new string[9];
    static int currentPlayer = 0;
    static bool gameRunning = false;
    static List<string> playerNames = new List<string>();

    static void Main(string[] args)
    {
        for (int i = 0; i < 9; i++) board[i] = i.ToString();

        TcpListener server = new TcpListener(IPAddress.Any, 8080);
        server.Start();
        Console.WriteLine("Server started. Waiting for clients...");

        while (true)
        {
            TcpClient client = server.AcceptTcpClient();
            Thread clientThread = new Thread(() => HandleClient(client));
            clientThread.Start();
        }
    }

    static void HandleClient(TcpClient client)
    {
        string clientName = null;
        try
        {
            NetworkStream stream = client.GetStream();
            StreamReader reader = new StreamReader(stream);
            StreamWriter writer = new StreamWriter(stream) { AutoFlush = true };

            // Receive client name
            clientName = reader.ReadLine();
            if (string.IsNullOrEmpty(clientName) || clients.ContainsKey(clientName))
            {
                writer.WriteLine("Invalid or duplicate name.");
                client.Close();
                return;
            }

            clients.TryAdd(clientName, client);
            Console.WriteLine($"{clientName} connected.");

            BroadcastClientList();

            // Handle client messages
            while (true)
            {
                string message = reader.ReadLine();
                if (message == null) break;
                if (message.StartsWith("/msg"))
                {
                    string[] parts = message.Split(new[] { ' ' }, 3, StringSplitOptions.None);

                    if (parts.Length == 3)
                    {
                        string recipientName = parts[1];
                        string directMessage = parts[2];

                        if (clients.TryGetValue(recipientName, out TcpClient recipientClient))
                        {
                            try
                            {
                                StreamWriter recipientWriter = new StreamWriter(recipientClient.GetStream()) { AutoFlush = true };
                                recipientWriter.WriteLine($"(Direct) {clientName}: {directMessage}");
                            }
                            catch
                            {
                                Console.WriteLine($"Failed to send direct message to {recipientName}.");
                            }
                        }
                        else
                        {
                            writer.WriteLine("Recipient not found.");
                        }
                    }
                    else
                    {
                        writer.WriteLine("Invalid message format. Use: /msg recipient_name message");
                    }
                }

               else if (message.StartsWith("/play"))
                {
                    if (!playerNames.Contains(clientName) && playerNames.Count < 2)
                    {
                        playerNames.Add(clientName);
                        writer.WriteLine(playerNames.Count == 1 ? "You are Player X." : "You are Player O.");

                        if (playerNames.Count == 2)
                        {
                            gameRunning = true;
                            Broadcast("Game started!", null);
                            BroadcastBoard();
                        }
                    }
                    else
                    {
                        writer.WriteLine("Cannot join the game. Either it is full or you are already a player.");
                    }
                }
                else if (message.StartsWith("/move") && gameRunning)
                {
                    if (playerNames[currentPlayer] == clientName)
                    {
                        string[] parts = message.Split(' ');
                        if (parts.Length == 2 && int.TryParse(parts[1], out int move) && move >= 0 && move < 9 && board[move] == move.ToString())
                        {
                            board[move] = currentPlayer == 0 ? "X" : "O";

                            if (CheckWinner())
                            {
                                Broadcast($"{clientName} wins!", null);
                                gameRunning = false;
                            }
                            else if (IsDraw())
                            {
                                Broadcast("It's a draw!", null);
                                gameRunning = false;
                            }
                            else
                            {
                                currentPlayer = (currentPlayer + 1) % 2;
                            }

                            BroadcastBoard();
                        }
                        else
                        {
                            writer.WriteLine("Invalid move.");
                        }
                    }
                    else
                    {
                        writer.WriteLine("Not your turn.");
                    }
                }
                else
                {
                    Broadcast($"{clientName}: {message}", clientName);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error with client {clientName}: {ex.Message}");
        }
        finally
        {
            if (clientName != null)
            {
                clients.TryRemove(clientName, out _);
                playerNames.Remove(clientName);

                // Reset the game if less than 2 players are left
                if (playerNames.Count < 2)
                {
                    gameRunning = false;
                    ResetBoard();
                }

                BroadcastClientList();
                Console.WriteLine($"{clientName} disconnected.");
            }

            client.Close();
        }
    }

    static void Broadcast(string message, string sender)
    {
        foreach (var client in clients)
        {
            if (client.Key != sender)
            {
                try
                {
                    StreamWriter writer = new StreamWriter(client.Value.GetStream()) { AutoFlush = true };
                    writer.WriteLine(message);
                }
                catch
                {
                    Console.WriteLine($"Failed to send message to {client.Key}.");
                }
            }
        }
    }

    static void BroadcastBoard()
    {
        Broadcast("Board:" + string.Join(",", board), null);
    }

    static void BroadcastClientList()
    {
        string clientList = string.Join(",", clients.Keys);
        Broadcast("Clients: " + clientList, null);
    }

    static void ResetBoard()
    {
        for (int i = 0; i < 9; i++)
        {
            board[i] = i.ToString();
        }
        currentPlayer = 0;
        Console.WriteLine("Game state reset.");
        Broadcast("Game has been reset due to player disconnection.", null);
    }

    static bool CheckWinner()
    {
        string[][] winPatterns = new string[][]
        {
            new string[] { "0", "1", "2" },
            new string[] { "3", "4", "5" },
            new string[] { "6", "7", "8" },
            new string[] { "0", "3", "6" },
            new string[] { "1", "4", "7" },
            new string[] { "2", "5", "8" },
            new string[] { "0", "4", "8" },
            new string[] { "2", "4", "6" }
        };

        foreach (var pattern in winPatterns)
        {
            if (board[int.Parse(pattern[0])] == board[int.Parse(pattern[1])] &&
                board[int.Parse(pattern[1])] == board[int.Parse(pattern[2])])
            {
                return true;
            }
        }

        return false;
    }

    static bool IsDraw()
    {
        return board.All(cell => cell == "X" || cell == "O");
    }
}
