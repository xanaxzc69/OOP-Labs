using System;
using System.Globalization;
using System.IO;
using System.Text;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Utils;

// Задача 4 (Lab12). Збереження стану між запусками програми.
//
// Формат файлу навмисно зроблено секційним:
//     [PATIENTS]
//     Іван,Петренко,15.03.1985,APositive,0501234567
//     [END]
// Рядок, що починається з «[», — це заголовок секції. Завдяки цьому
// завтра можна додати секцію [APPOINTMENTS] поряд, і старий код
// просто пропустить її, не зламавшись.
public class SessionManager
{
    private const string SectionPatients = "[PATIENTS]";
    private const string SectionEnd = "[END]";
    private const int FieldCount = 5;

    private readonly string _sessionPath;

    public SessionManager(string sessionPath = "session.dat")
    {
        _sessionPath = sessionPath;
    }

    public string SessionPath => _sessionPath;

    public bool Exists()
    {
        return File.Exists(_sessionPath);
    }

    // ---------- Збереження ----------
    //
    // Файл перезаписується цілком (append = false): сесія — це знімок
    // поточного стану, а не історія. Дописування давало б дублікати
    // при кожному збереженні.
    public void Save(Clinic clinic)
    {
        Patient[] list = clinic.Patients.GetAll();

        using (StreamWriter writer = new StreamWriter(_sessionPath, false, Encoding.UTF8))
        {
            writer.WriteLine(SectionPatients);

            for (int i = 0; i < list.Length; i++)
            {
                Patient p = list[i];
                // {p.DateOfBirth:dd.MM.yyyy} — формат дати просто в рядку інтерполяції
                writer.WriteLine($"{p.FirstName},{p.LastName},{p.DateOfBirth:dd.MM.yyyy},{p.BloodType},{p.Phone}");
            }

            writer.WriteLine(SectionEnd);
        }
    }

    // ---------- Завантаження ----------
    //
    // Повертає int, а не bool, бо користувачеві корисно знати саме
    // кількість: «Завантажено 2 пацієнтів» інформативніше за «успішно».
    // Нуль одночасно означає і «файлу немає», і «нічого не додано».
    public int Load(Clinic clinic)
    {
        if (!File.Exists(_sessionPath))
        {
            return 0;
        }

        string[] lines = File.ReadAllLines(_sessionPath, Encoding.UTF8);

        // Поточна секція. Поки вона порожня, ми ще не дійшли до жодного
        // заголовка, тому всі такі рядки ігноруємо.
        string section = "";
        int added = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("["))
            {
                section = line;
                continue;
            }

            // Дані поза секцією пацієнтів нас не стосуються
            if (section != SectionPatients)
            {
                continue;
            }

            try
            {
                string[] parts = line.Split(',');
                if (parts.Length != FieldCount)
                {
                    continue;   // пошкоджений рядок — пропускаємо
                }

                string firstName = parts[0].Trim();
                string lastName = parts[1].Trim();
                DateTime dateOfBirth = DateTime.ParseExact(parts[2].Trim(), "dd.MM.yyyy",
                                                           CultureInfo.InvariantCulture);
                BloodType bloodType = (BloodType)Enum.Parse(typeof(BloodType), parts[3].Trim());
                string phone = parts[4].Trim();

                // Сесія зберігає ВСІХ пацієнтів, зокрема й початкових,
                // яких програма створює при старті. Без цієї перевірки
                // кожен запуск подвоював би картотеку.
                if (AlreadyExists(clinic, firstName, lastName, dateOfBirth))
                {
                    continue;
                }

                Patient patient = new Patient(firstName, lastName, dateOfBirth, bloodType, phone);
                if (clinic.Patients.Add(patient))
                {
                    added++;
                }
            }
            catch (Exception)
            {
                // Краще завантажити 9 пацієнтів із 10, ніж впасти через
                // один зіпсований рядок і не завантажити жодного.
                continue;
            }
        }

        return added;
    }

    // Пацієнт вважається тим самим, якщо збігаються ім'я, прізвище
    // і дата народження. Id для порівняння не годиться: лічильник
    // _nextId статичний, і при новому запуску ті самі люди отримають
    // інші номери.
    private static bool AlreadyExists(Clinic clinic, string firstName, string lastName, DateTime dateOfBirth)
    {
        Patient[] existing = clinic.Patients.GetAll();

        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i].FirstName == firstName
                && existing[i].LastName == lastName
                && existing[i].DateOfBirth.Date == dateOfBirth.Date)
            {
                return true;
            }
        }

        return false;
    }
}
