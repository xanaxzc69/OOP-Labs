using System;
using System.IO;
using System.Text;
using ClinicApp.Events;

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
    // Тека для термінових сповіщень (Задача 2, Lab13)
    private const string AlertsDir = "alerts";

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

    // =================================================================
    //  Задача 2 (Lab13). Журнал як підписник
    //
    //  Раніше Program.cs після кожної дії сам викликав LogInfo. Варто
    //  було забути один виклик у новому пункті меню — і дія не
    //  потрапляла в журнал. Тепер навпаки: менеджери лише повідомляють,
    //  що сталося, а журнал реагує сам. Забути вже неможливо.
    //
    //  Кожен обробник має стандартну сигнатуру (object sender, T e),
    //  якої вимагає EventHandler<T>. Короткі обробники записані тілом-
    //  виразом, бо вся їхня робота — скласти один рядок.
    // =================================================================

    public void OnPatientAdded(object sender, PatientEventArgs e)
        => LogInfo($"Новий пацієнт #{e.PatientId}: {e.FullName}");

    public void OnAppointmentBooked(object sender, AppointmentEventArgs e)
        => LogInfo($"Запис #{e.AppointmentId} створено: пацієнт #{e.PatientId} → лікар #{e.DoctorId}");

    public void OnAppointmentCancelled(object sender, AppointmentEventArgs e)
        => LogInfo($"Запис #{e.AppointmentId} скасовано: {Describe(e.Notes)}");

    public void OnAppointmentCompleted(object sender, AppointmentEventArgs e)
        => LogInfo($"Прийом #{e.AppointmentId} завершено");

    public void OnPaymentReceived(object sender, PaymentEventArgs e)
        => LogInfo($"Оплата запису #{e.AppointmentId}: {e.Amount.ToString("F2")} грн");

    public void OnPlanCompleted(object sender, TreatmentPlanEventArgs e)
        => LogInfo($"План лікування #{e.PlanId} завершено: {e.Diagnosis}");

    // Терміновий запис обробляється окремо від звичайного: у журналі він
    // позначається рівнем WARN, щоб не губитися серед сотень INFO, і
    // додатково дублюється в окремий файл термінових сповіщень за день.
    public void OnUrgentAppointmentBooked(object sender, AppointmentEventArgs e)
    {
        string reason = Describe(e.Notes);

        LogWarning($"ТЕРМІНОВИЙ запис #{e.AppointmentId}: {reason}");

        WriteAlert($"Запис #{e.AppointmentId} | пацієнт #{e.PatientId} -> лікар #{e.DoctorId} | " +
                   $"{e.ScheduledAt.ToString("dd.MM.yyyy HH:mm")} | {reason}");
    }

    // Окремий файл термінових сповіщень: alerts/urgent_yyyy-MM-dd.txt.
    // Теку створюємо перед записом — CreateDirectory не кидає винятку,
    // якщо вона вже існує.
    private void WriteAlert(string message)
    {
        Directory.CreateDirectory(AlertsDir);

        string path = Path.Combine(AlertsDir, $"urgent_{DateTime.Now.ToString("yyyy-MM-dd")}.txt");
        string line = $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] {message}";

        File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
    }

    private static string Describe(string note)
    {
        return note == null || note.Length == 0 ? "причина не вказана" : note;
    }
}
