using Common;
using HtmlAgilityPack;
using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    public class Program
    {
        static string latestjson = "[]";
        static void Main()
        {
            CultureInfo ru = new CultureInfo("ru-RU");
            Trace.Listeners.Add(new TextWriterTraceListener("log.txt"));
            Trace.AutoFlush = true;

            Console.WriteLine("Введите период обновления в секундах");
            int second = int.Parse(Console.ReadLine());

            Console.WriteLine("Введите час за который показать новости");
            DateTime Date = DateTime.ParseExact(Console.ReadLine(), "HH", null);

            HttpClient client = new HttpClient();

            Task.Run(() =>
            {
                TcpListener server = new TcpListener(5000);
                server.Start();
                while (true)
                {
                    using TcpClient client = server.AcceptTcpClient();
                    using NetworkStream stream = client.GetStream();

                    Byte[] data = Encoding.UTF8.GetBytes(latestjson);
                    stream.Write(data, 0, data.Length);
                }
            });
            while (true)
            {
                HttpResponseMessage response = client.GetAsync("https://lenta.ru/parts/news/").Result;
                string html = response.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("Status" + response.StatusCode);
                Trace.WriteLine("html" + html);

                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(html);
                var cards = doc.DocumentNode.SelectNodes("//li[contains(@class, 'parts-page__item')]");
                List<NewsItem> newList = new List<NewsItem>();
                foreach (var card in cards)
                {
                    var titleNode = card.SelectSingleNode(".//h3[contains(@class, 'card-full-news__title')]");
                    var HourNode = card.SelectSingleNode(".//time[contains(@class, 'card-full-news__date')]");
                    var LinkNode = card.SelectSingleNode(".//a[contains(@class, 'card-full-news') and contains(@class, '_parts-news')]");

                    if (titleNode == null || HourNode == null || LinkNode == null)
                        continue;

                    string title = titleNode.InnerText.Trim();
                    string dateHourNode = HourNode.InnerText.Trim();
                    DateTime dateHour = DateTime.Parse(dateHourNode, ru);
                    var link = LinkNode.GetAttributeValue("href", "");

                    if (Date.Hour != dateHour.Hour)
                        continue;

                    newList.Add(new NewsItem(title, dateHour, link));

                    Console.WriteLine($"{title} | {dateHour} | {link}");
                    
                }
                latestjson = JsonSerializer.Serialize(newList);
                Thread.Sleep(second * 1000);
            }
        }
    }
}