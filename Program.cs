using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using CarInsuranceSales.Services;

namespace CarInsuranceSales
{
    class Program
    {
        private static TelegramBotClient _botClient = null!;
        private static TelegramMessageHandler _messageHandler = null!;

        static async Task Main(string[] args)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string botToken = config["TelegramBotToken"] ?? throw new ArgumentException("TelegramBotToken відсутній!");
            string mindeeKey = config["MindeeApiKey"] ?? throw new ArgumentException("MindeeApiKey відсутній!");

            // 1. Зчитуємо ID моделі з appsettings.json
            string mindeeModelId = config["MindeeModelId"] ?? throw new ArgumentException("MindeeModelId відсутній!");

            _botClient = new TelegramBotClient(botToken);

            // 2. Передаємо обидва параметри: ключ ТА id моделі
            var mindeeService = new MindeeIntegrationService(mindeeKey, mindeeModelId);

            _messageHandler = new TelegramMessageHandler(_botClient, mindeeService);

            using CancellationTokenSource cts = new CancellationTokenSource();

            _botClient.OnMessage += OnMessage;
            _botClient.OnError += OnError;

            var me = await _botClient.GetMe();
            Console.WriteLine($"Бот запущений і працює: @{me.Username}");
            Console.ReadLine();
            cts.Cancel();
        }

        static async Task OnMessage(Message message, UpdateType type)
        {
            await _messageHandler.HandleMessageAsync(message);
        }

        static Task OnError(Exception exception, HandleErrorSource source)
        {
            Console.WriteLine($"Помилка: {exception.Message}");
            return Task.CompletedTask;
        }
    }
}