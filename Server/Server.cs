using System.Net;
using System.Net.Sockets;
using System.Text;

class Server
{
    private const int PORT = 27015;
    private const int WIDTH = 20;
    private const int HEIGHT = 10;
    private static char[,] map = new char[HEIGHT, WIDTH];
    private static int redX = 1, redY = 1;
    private static int blueX = 1, blueY = 1;
    private static int redScore = 0, blueScore = 0;
    private static bool gameOver = false;
    private static DateTime startTime;

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "SERVER SIDE";
        Console.WriteLine("Процес сервера запущено!");

        GenerateMap();
        startTime = DateTime.Now;

        var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(IPAddress.Any, PORT));
        listener.Listen(1);
        Console.WriteLine("Очікування клієнта...");

        var client = await listener.AcceptAsync();
        Console.WriteLine("Клієнт підключився!");

        await SendMapAsync(client);

        var buffer = new byte[128];
        while (!gameOver)
        {
            if ((DateTime.Now - startTime).TotalSeconds >= 60)
            {
                gameOver = true;
                break;
            }

            int received = await client.ReceiveAsync(buffer, SocketFlags.None);
            if (received <= 0) break;

            string coords = Encoding.UTF8.GetString(buffer, 0, received).Trim();
            string[] parts = coords.Split(' ');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int x) &&
                int.TryParse(parts[1], out int y))
            {
                if (IsWalkable(x, y))
                {
                    if (map[y, x] == 'C') blueScore++;
                    if (map[y, x] == 'F') gameOver = true;
                    blueX = x;
                    blueY = y;
                }
            }

            MoveRed();
            DrawMap();
            await SendMapAsync(client);
        }

        string result = $"Гра завершена! Скарби: 😃={blueScore}, 😡={redScore}. " +
                        (blueScore > redScore ? "Переміг клієнт!" :
                         redScore > blueScore ? "Переміг сервер!" : "Нічия!");
        await client.SendAsync(Encoding.UTF8.GetBytes(result), SocketFlags.None);
        Console.WriteLine(result);

        client.Close();
        Console.WriteLine("З’єднання завершено.");
    }

    static void GenerateMap()
    {
        for (int y = 0; y < HEIGHT; y++)
        {
            for (int x = 0; x < WIDTH; x++)
            {
                if (x == 0 || y == 0 || x == WIDTH - 1 || y == HEIGHT - 1)
                    map[y, x] = '#';
                else
                    map[y, x] = ' ';
            }
        }
        map[2, 5] = 'C';
        map[3, 10] = 'C';
        map[5, 15] = 'C';
        map[HEIGHT - 2, WIDTH - 2] = 'F';
    }

    static void DrawMap()
    {
        Console.Clear();
        for (int y = 0; y < HEIGHT; y++)
        {
            for (int x = 0; x < WIDTH; x++)
            {
                if (x == blueX && y == blueY)
                    Console.Write("😃");
                else if (x == redX && y == redY)
                    Console.Write("😡");
                else
                    Console.Write(map[y, x]);
            }
            Console.WriteLine();
        }
        Console.WriteLine($"Скарби: 😃={blueScore}, 😡={redScore}");
    }

    static async Task SendMapAsync(Socket client)
    {
        StringBuilder sb = new StringBuilder();
        for (int y = 0; y < HEIGHT; y++)
        {
            for (int x = 0; x < WIDTH; x++)
            {
                if (x == blueX && y == blueY)
                    sb.Append('B');
                else if (x == redX && y == redY)
                    sb.Append('R');
                else
                    sb.Append(map[y, x]);
            }
            sb.Append('\n');
        }
        sb.Append($"Скарби клієнта: {blueScore}\n");
        byte[] data = Encoding.UTF8.GetBytes(sb.ToString());
        await client.SendAsync(data, SocketFlags.None);
    }

    static bool IsWalkable(int x, int y)
    {
        return x >= 0 && x < WIDTH && y >= 0 && y < HEIGHT && map[y, x] != '#';
    }

    static void MoveRed()
    {
        int targetX = WIDTH - 2;
        if (redX < targetX && IsWalkable(redX + 1, redY))
        {
            redX++;
            if (map[redY, redX] == 'C') redScore++;
            if (map[redY, redX] == 'F') gameOver = true;
        }
    }
}