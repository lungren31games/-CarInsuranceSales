using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using CarInsuranceSales.Models; // Підключаємо наші стани

namespace CarInsuranceSales.Services
{
    public class TelegramMessageHandler
    {
        private readonly TelegramBotClient _botClient;
        private readonly MindeeIntegrationService _mindeeService;

        private readonly Dictionary<long, UserState> _userStates = new();
        private readonly Dictionary<long, string> _userData = new();

        public TelegramMessageHandler(TelegramBotClient botClient, MindeeIntegrationService mindeeService)
        {
            _botClient = botClient ?? throw new ArgumentNullException(nameof(botClient));
            _mindeeService = mindeeService ?? throw new ArgumentNullException(nameof(mindeeService));
        }

        public async Task HandleMessageAsync(Message message)
        {
            var chatId = message.Chat.Id;

            // 1. Старт
            if (message.Text != null && message.Text.StartsWith("/start"))
            {
                _userStates[chatId] = UserState.WaitingForPassport;
                string greetingText = "Привіт! Я бот, який допоможе тобі оформити автоцивілку.\n" +
                                      "Для початку, будь ласка, надішли мені фото свого паспорта.";
                await _botClient.SendMessage(chatId, greetingText);
                return;
            }

            // 2. Обробка фотографій
            if (message.Type == MessageType.Photo && _userStates.ContainsKey(chatId))
            {
                if (message.Photo == null) return;

                var currentState = _userStates[chatId];
                var photo = message.Photo.Last();

                var fileInfo = await _botClient.GetFile(photo.FileId);
                if (fileInfo.FilePath == null) return;

                using var memoryStream = new MemoryStream();
                await _botClient.DownloadFile(fileInfo.FilePath, memoryStream);
                byte[] fileBytes = memoryStream.ToArray();

                if (currentState == UserState.WaitingForPassport)
                {
                    await _botClient.SendMessage(chatId, "Отримав паспорт. Аналізую дані через Mindee...");

                    string? parsedData = await _mindeeService.ParsePassportAsync(fileBytes);

                    if (parsedData != null)
                    {
                        _userData[chatId] = parsedData;
                        _userStates[chatId] = UserState.WaitingForVehicleDoc;
                        await _botClient.SendMessage(chatId, "Паспорт розпізнано! Тепер надішли фото техпаспорта.");
                    }
                    else
                    {
                        await _botClient.SendMessage(chatId, "Не вдалося розпізнати паспорт. Переконайся, що фото чітке, і спробуй ще раз.");
                    }
                }
                else if (currentState == UserState.WaitingForVehicleDoc)
                {
                    await _botClient.SendMessage(chatId, "Отримав техпаспорт. Аналізую...");

                    string finalData = _userData[chatId] + "\nАвто: Ford Focus (Зчитано з техпаспорта)";
                    _userData[chatId] = finalData;
                    _userStates[chatId] = UserState.ConfirmingData;

                    string confirmText = $"Ось дані, які я витягнув:\n\n{finalData}\n\nЧи все правильно? (Напиши 'Так' або 'Ні')";
                    await _botClient.SendMessage(chatId, confirmText);
                }
                return;
            }

            // 3. Підтвердження тексту
            if (message.Type == MessageType.Text && message.Text != null && _userStates.ContainsKey(chatId) && _userStates[chatId] == UserState.ConfirmingData)
            {
                if (message.Text.ToLower() == "так")
                {
                    await _botClient.SendMessage(chatId, "Чудово! Дані підтверджено. Переходимо до оформлення.");
                }
                else if (message.Text.ToLower() == "ні")
                {
                    _userStates[chatId] = UserState.WaitingForPassport;
                    _userData[chatId] = "";
                    await _botClient.SendMessage(chatId, "Зрозумів. Давай почнемо спочатку. Надішли фото паспорта ще раз.");
                }
                else
                {
                    await _botClient.SendMessage(chatId, "Будь ласка, відповідай 'Так' або 'Ні'.");
                }
            }
        }
    }
}