# Client-Server-Tic-Tac-Toe-game
Client–Server Tic Tac Toe game
# Tic Tac Toe (Client–Server C# Game)

## Overview
Tic Tac Toe (also known as Tik Tak Game) is a two-player game built using C# with a Client–Server architecture.  
The server manages game sessions, player turns, and win logic, while the client provides a graphical user interface for players to connect and play in real time over a local network or internet.

---

## Architecture

### Client Side
- Developed in C# using WinForms or WPF.
- Handles:
  - Player input (X or O)
  - Sending moves to the server using TCP or socket communication
  - Receiving updates from the server about the game board and turn
  - Displaying the board, turns, and game result

### Server Side
- Developed using C# Console Application or ASP.NET Core.
- Responsibilities:
  - Accept multiple client connections
  - Manage player sessions and turns
  - Validate moves and detect invalid actions
  - Determine win or draw conditions
  - Send updated board state to all clients




---

## How to Run

### Server
1. Open the `ServerApp` project in Visual Studio.
2. Run the project. The console will show:
3. Keep the server running while clients connect.

### Client
1. Open the `ClientApp` project in Visual Studio.
2. In `App.config`, set the server IP and port:
```xml
<appSettings>
    <add key="ServerIP" value="127.0.0.1"/>
    <add key="ServerPort" value="8080"/>
</appSettings>

