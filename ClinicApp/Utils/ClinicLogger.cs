using System;
using System.IO;
using System.Text;

namespace ClinicApp.Utils;

// Задача 1 (Lab12). Журнал подій клініки.
//
// Весь сенс класу — у тому, що файл лише ДОПИСУЄТЬСЯ. Перезапису немає
// ніде, крім явного Clear(): історія дій не повинна зникати від того,
// що програму перезапустили.
//
// Формат рядка однаковий для всіх рівнів:
//     [yyyy-MM-dd HH:mm:ss] [LEVEL] повідомлення
// Завдяки часовій мітці запис зрозумілий без контексту: видно, коли саме
// це сталося і наскільки серйозно.
public class ClinicLogger
{
    // Шлях задається один раз у конструкторі й далі не змінюється
    private readonly string _logPath;

    public ClinicLogger(string logPath = "clinic.log")
    {
        _logPath = logPath;
    }

    // Знадобиться меню, щоб показати користувачеві, де саме лежить журнал
    public string LogPath => _logPath;

    // ---------- Три рівні запису ----------
    //
    // Усі три звертаються до одного приватного методу. Якби кожен складав
    // рядок самостійно, формат рано чи пізно розійшовся б між рівнями.

    public void LogInfo(string message)
    {
        Write("INFO", message);
    }

    public void LogWarning(string message)
    {
        Write("WARN", message);
    }

    public void LogError(string message)
    {
        Write("ERROR", message);
    }

    // Єдине місце, де формується рядок журналу
    private void Write(string level, string message)
    {
        // {level,-5} вирівнює рівень по лівому краю в 5 символів,
        // щоб колонка з повідомленнями не «стрибала»: [INFO ], [WARN ], [ERROR]
        string line = $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] [{level,-5}] {message}";

        // AppendAllText дописує в кінець і сам створює файл, якщо його ще немає.
        // Encoding.UTF8 обов'язковий, інакше кирилиця перетвориться на знаки питання.
        File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
    }

    // ---------- Перегляд останніх N рядків ----------
    //
    // Два граничні випадки, через які метод не має падати:
    //   - файлу ще немає взагалі;
    //   - рядків у файлі менше, ніж попросили.
    // В обох випадках повертається коректний масив, а не виняток.
    public string[] GetLastLines(int n)
    {
        if (n <= 0 || !File.Exists(_logPath))
        {
            return new string[0];
        }

        string[] all = File.ReadAllLines(_logPath, Encoding.UTF8);

        // Скільки рядків пропустити з початку. Якщо в журналі рядків менше,
        // ніж просять, пропускати нічого — беремо все, що є.
        int skip = all.Length - n;
        if (skip < 0)
        {
            skip = 0;
        }

        string[] result = new string[all.Length - skip];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = all[skip + i];
        }
        return result;
    }

    // Очистити журнал. Якщо файлу немає — просто нічого не робимо.
    public void Clear()
    {
        if (File.Exists(_logPath))
        {
            File.Delete(_logPath);
        }
    }

    public bool Exists()
    {
        return File.Exists(_logPath);
    }
}
