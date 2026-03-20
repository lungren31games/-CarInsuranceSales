using System;
using System.Threading.Tasks;
using Mindee;
using Mindee.Input;
using Mindee.Parsing.V2.Field; // Підключаємо V2 парсинг

namespace CarInsuranceSales.Services
{
    public class MindeeIntegrationService
    {
        private readonly MindeeClientV2 _mindeeClient;
        private readonly string _modelId;

        public MindeeIntegrationService(string apiKey, string modelId)
        {
            // Ініціалізуємо офіційний V2 клієнт
            _mindeeClient = new MindeeClientV2(apiKey);
            _modelId = modelId;
        }

        public async Task<string?> ParsePassportAsync(byte[] fileBytes)
        {
            try
            {
                // 1. Встановлюємо параметри (вказуємо ID твоєї моделі)
                var inferenceParams = new InferenceParameters(modelId: _modelId);

                // 2. Завантажуємо файл з оперативної пам'яті (байти від Telegram)
                var inputSource = new LocalInputSource(fileBytes, "passport.jpg");

                Console.WriteLine("Відправка документа в Mindee V2... Зачекайте.");

                // 3. Відправляємо і чекаємо (SDK сам робить polling під капотом)
                var response = await _mindeeClient.EnqueueAndGetInferenceAsync(inputSource, inferenceParams);

                Console.WriteLine("Розпізнавання успішне!");

                // 4. SDK має вбудований метод ToString(), який дуже красиво форматує всі знайдені поля
                return response.Inference.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка Mindee SDK V2: {ex.Message}");
                return null;
            }
        }
    }
}