using System;
using System.Globalization;
using System.IO;
using System.Text;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Utils;

// Задача 3 (Lab12). Імпорт пацієнтів із CSV.
//
// Головна вимога — імпорт має пережити «брудний» файл. Один поганий
// рядок не повинен зупиняти обробку решти, тому try/catch стоїть
// усередині циклу, навколо обробки ОДНОГО рядка, а не навколо всього
// циклу. Якби catch охоплював цикл, перша ж помилка обірвала б імпорт
// і решта коректних пацієнтів так і не потрапили б у систему.
//
// Очікуваний формат файлу:
//     FirstName,LastName,DateOfBirth,BloodType,Phone
//     Іван,Петренко,15.03.1985,APositive,0501234567
public static class CsvImporter
{
    private const int FieldCount = 5;

    public static ImportResult ImportPatients(Clinic clinic, string filePath)
    {
        ImportResult result = new ImportResult();

        // Відсутній файл — теж помилка імпорту, а не привід упасти.
        // Номер рядка 0 означає «проблема не в рядку, а у файлі загалом».
        if (!File.Exists(filePath))
        {
            result.AddError(0, $"Файл не знайдено: {filePath}");
            return result;
        }

        string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);

        for (int i = 0; i < lines.Length; i++)
        {
            // Для людини рядки нумеруються з одиниці, а не з нуля
            int lineNumber = i + 1;
            string line = lines[i];

            // Перший рядок — заголовок із назвами стовпців
            if (i == 0)
            {
                continue;
            }

            // Порожні рядки (зокрема в кінці файлу) просто пропускаємо,
            // помилкою вони не вважаються
            if (line.Trim().Length == 0)
            {
                continue;
            }

            try
            {
                string[] parts = line.Split(',');

                // Перевіряємо кількість полів ДО звернення до parts[2]:
                // інакше короткий рядок дав би IndexOutOfRangeException
                if (parts.Length != FieldCount)
                {
                    throw new FormatException($"Рядок має {parts.Length} {FieldWord(parts.Length)} замість {FieldCount}.");
                }

                string firstName = parts[0].Trim();
                string lastName = parts[1].Trim();
                string dateText = parts[2].Trim();
                string bloodText = parts[3].Trim();
                string phone = parts[4].Trim();

                // Порожні обов'язкові поля перевіряємо тут, хоча конструктор
                // Patient теж їх не пропустить. Сенс у формулюванні: користувач
                // має прочитати «Ім'я не може бути порожнім», а не системне
                // повідомлення про невдалий розбір наступного поля.
                if (firstName.Length == 0)
                {
                    throw new FormatException("Ім'я не може бути порожнім.");
                }
                if (lastName.Length == 0)
                {
                    throw new FormatException("Прізвище не може бути порожнім.");
                }

                // ParseExact приймає лише формат dd.MM.yyyy і кидає виняток
                // на будь-чому іншому. InvariantCulture потрібна, щоб
                // результат не залежав від регіональних налаштувань машини.
                DateTime dateOfBirth;
                try
                {
                    dateOfBirth = DateTime.ParseExact(dateText, "dd.MM.yyyy", CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    throw new FormatException($"Некоректна дата «{dateText}». Потрібен формат дд.мм.рррр.");
                }

                // Enum.Parse кидає виняток, якщо такого значення в BloodType немає.
                // Перехоплюємо його тут, щоб замінити системний текст зрозумілим.
                BloodType bloodType;
                try
                {
                    bloodType = (BloodType)Enum.Parse(typeof(BloodType), bloodText);
                }
                catch (Exception)
                {
                    throw new FormatException($"Невідома група крові «{bloodText}».");
                }

                // Валідацію імені, прізвища й телефону окремо писати не треба:
                // вона вже є в конструкторі Patient ще з Лаби 05 і спрацює сама.
                Patient patient = new Patient(firstName, lastName, dateOfBirth, bloodType, phone);

                if (clinic.Patients.Add(patient))
                {
                    result.AddSuccess();
                }
                else
                {
                    result.AddError(lineNumber, "Не вдалося додати пацієнта до картотеки.");
                }
            }
            catch (Exception ex)
            {
                // Сюди потрапляє будь-яка причина зіпсованого рядка:
                // не та кількість полів, неправильна дата, невідома група
                // крові, порожнє ім'я, телефон не з 10 цифр.
                result.AddError(lineNumber, ex.Message);
            }
        }

        return result;
    }

    // Узгодження числівника зі словом «поле»: 1 поле, 2-4 поля, 5+ полів.
    // Окремо враховано 11-14, де попри закінчення 1-4 потрібне «полів».
    private static string FieldWord(int count)
    {
        int lastTwo = count % 100;
        if (lastTwo >= 11 && lastTwo <= 14)
        {
            return "полів";
        }

        int last = count % 10;
        if (last == 1)
        {
            return "поле";
        }
        if (last >= 2 && last <= 4)
        {
            return "поля";
        }
        return "полів";
    }
}
