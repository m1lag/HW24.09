using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    private const int PORT = 27015;
    private static int x = 1, y = 1;

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "CLIENT SIDE";

        var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        client.Connect(new IPEndPoint(IPAddress.Loopback, PORT));
        Console.WriteLine("Підключення до сервера встановлено.");

        var buffer = new byte[2048];
        int received = await client.ReceiveAsync(buffer, SocketFlags.None);
        string map = Encoding.UTF8.GetString(buffer, 0, received);
        DrawMap(map);

        while (true)
        {
            ConsoleKey key = Console.ReadKey(true).Key;
            int newX = x, newY = y;

            if (key == ConsoleKey.UpArrow) newY--;
            else if (key == ConsoleKey.DownArrow) newY++;
            else if (key == ConsoleKey.LeftArrow) newX--;
            else if (key == ConsoleKey.RightArrow) newX++;

            string coords = $"{newX:D3} {newY:D3}";
            Console.WriteLine($"Координати надіслані: {coords}");

            byte[] data = Encoding.UTF8.GetBytes(coords);
            await client.SendAsync(data, SocketFlags.None);

            received = await client.ReceiveAsync(buffer, SocketFlags.None);
            map = Encoding.UTF8.GetString(buffer, 0, received);

            if (map.Contains("Гра завершена"))
            {
                Console.Clear();
                Console.WriteLine(map);
                break;
            }

            x = newX;
            y = newY;
            DrawMap(map);
        }

        client.Shutdown(SocketShutdown.Send);
        client.Close();
        Console.WriteLine("З’єднання з сервером закрито.");
    }

    static void DrawMap(string map)
    {
        string[] lines = map.Split('\n');
        string scoreLine = lines[lines.Length - 2];
        string mapBody = string.Join('\n', lines.Take(lines.Length - 2));

        Console.Clear();
        Console.WriteLine(mapBody);
        Console.WriteLine(scoreLine);
    }
}