using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ClinicApp.Interfaces;
using ClinicApp.Models;

namespace ClinicApp.Utils;

// Задача 2 (Lab12). Експорт звітів у текстові файли.
//
// Відмінність від журналу з Задачі 1: там файл дописувався, тут — кожен
// звіт перезаписується цілком (StreamWriter з append = false). Звіт — це
// зріз стану на момент генерації, дописувати до нього не має сенсу.
//
// Усі чотири звіти складені за однією схемою:
//     заголовок -> дата генерації -> роздільник -> нумеровані рядки ->
//     роздільник -> підсумок
// Схему задають WriteHeader і WriteFooter, тому жоден звіт не може
// випасти з загального формату.
public class ClinicExporter
{
    private const string Separator = "----------------------------------------";

    private readonly Clinic _clinic;
    private readonly string _baseDir;

    public ClinicExporter(Clinic clinic, string baseDir = "reports")
    {
        _clinic = clinic;
        _baseDir = baseDir;
    }

    // ---------- Спільна частина для всіх експортів ----------

    // Тека reports/yyyy-MM-dd/ — своя на кожен день.
    // Path.Combine збирає шлях правильно для будь-якої ОС: на Windows
    // підставить "\", на Linux — "/". Руками склеювати через "/" не можна.
    // Directory.CreateDirectory не кидає винятку, якщо тека вже існує,
    // тому перевіряти її наявність окремо не треба.
    private string PrepareDirectory()
    {
        string dir = Path.Combine(_baseDir, DateTime.Now.ToString("yyyy-MM-dd"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void WriteHeader(StreamWriter writer, string title)
    {
        writer.WriteLine($"=== {title} ===");
        writer.WriteLine($"Згенеровано: {DateTime.Now.ToString("dd.MM.yyyy HH:mm")}");
        writer.WriteLine(Separator);
    }

    private static void WriteFooter(StreamWriter writer, int count)
    {
        writer.WriteLine(Separator);
        writer.WriteLine($"Всього: {count}");
    }

    // ---------- Чотири звіти ----------

    // Кожен метод повертає шлях до створеного файлу, щоб меню могло
    // показати користувачеві, куди саме збережено звіт.
    public string ExportPatients()
    {
        string path = Path.Combine(PrepareDirectory(), "patients.txt");
        Patient[] list = _clinic.Patients.GetAll();

        // using гарантує, що файл закриється навіть у разі винятку всередині
        // блока. Без нього потік міг би лишитися відкритим, а частина даних —
        // у буфері, тобто у файлі їх просто не було б.
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            WriteHeader(writer, "Пацієнти — звіт");

            for (int i = 0; i < list.Length; i++)
            {
                Patient p = list[i];
                // {i + 1,3} вирівнює номер по правому краю в 3 символи
                writer.WriteLine($"{i + 1,3}. [{p.Id}] {p.FullName} | {ClinicFormatter.FormatAge(p.Age)} | " +
                                 $"{ClinicFormatter.FormatBloodType(p.BloodType)} | {ClinicFormatter.FormatPhone(p.Phone)}");
            }

            WriteFooter(writer, list.Length);
        }

        return path;
    }

    public string ExportAppointments()
    {
        string path = Path.Combine(PrepareDirectory(), "appointments.txt");
        Appointment[] list = _clinic.Appointments.GetAll();

        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            WriteHeader(writer, "Записи на прийом — звіт");

            for (int i = 0; i < list.Length; i++)
            {
                Appointment a = list[i];
                writer.WriteLine($"{i + 1,3}. [{a.Id}] {a.ScheduledAt.ToString("dd.MM.yyyy HH:mm")} | " +
                                 $"{DescribePatient(a.PatientId)} -> {DescribeDoctor(a.DoctorId)} | " +
                                 $"{a.DurationMinutes} хв | {a.Status} | {a.GetCost().ToString("F2")} грн");
            }

            WriteFooter(writer, list.Length);
        }

        return path;
    }

    public string ExportBilling()
    {
        string path = Path.Combine(PrepareDirectory(), "billing.txt");
        IPayable[] unpaid = _clinic.Billing.GetUnpaid();

        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            WriteHeader(writer, "Неоплачені записи — звіт");

            for (int i = 0; i < unpaid.Length; i++)
            {
                // IPayable знає лише про суму й факт оплати. Деталі запису
                // доступні тільки після приведення типу, тому перевіряємо as.
                Appointment a = unpaid[i] as Appointment;
                if (a != null)
                {
                    writer.WriteLine($"{i + 1,3}. [{a.Id}] {a.ScheduledAt.ToString("dd.MM.yyyy HH:mm")} | " +
                                     $"{DescribePatient(a.PatientId)} | до сплати: {a.Amount.ToString("F2")} грн");
                }
                else
                {
                    writer.WriteLine($"{i + 1,3}. до сплати: {unpaid[i].Amount.ToString("F2")} грн");
                }
            }

            WriteFooter(writer, unpaid.Length);
            writer.WriteLine($"Загальний борг: {_clinic.Billing.GetTotalDebt().ToString("F2")} грн");
            writer.WriteLine($"Усього сплачено: {_clinic.Billing.GetTotalPaid().ToString("F2")} грн");
        }

        return path;
    }

    public string ExportTreatmentPlans()
    {
        string path = Path.Combine(PrepareDirectory(), "treatment_plans.txt");
        List<TreatmentPlan> list = _clinic.TreatmentPlans.GetAll();

        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            WriteHeader(writer, "Плани лікування — звіт");

            for (int i = 0; i < list.Count; i++)
            {
                TreatmentPlan plan = list[i];
                writer.WriteLine($"{i + 1,3}. [{plan.Id}] {DescribePatient(plan.PatientId)} | {plan.Diagnosis} | " +
                                 $"{plan.StartDate.ToString("dd.MM.yyyy")} – {plan.EndDate.ToString("dd.MM.yyyy")} " +
                                 $"({plan.DurationDays} дн.) | {plan.Cost.ToString("F2")} грн | {plan.Status}");
            }

            WriteFooter(writer, list.Count);
        }

        return path;
    }

    // ---------- Усе одразу ----------

    // Повертає шляхи всіх чотирьох файлів у тому самому порядку,
    // у якому вони перелічені в специфікації.
    public string[] ExportAll()
    {
        string[] paths = new string[4];
        paths[0] = ExportPatients();
        paths[1] = ExportAppointments();
        paths[2] = ExportBilling();
        paths[3] = ExportTreatmentPlans();
        return paths;
    }

    // ---------- Допоміжне ----------
    //
    // У звіті має стояти прізвище, а не голий номер: читач звіту не
    // зобов'язаний тримати в голові, хто такий пацієнт #4.

    private string DescribePatient(int patientId)
    {
        Patient p = _clinic.Patients.FindById(patientId);
        return p != null ? $"{p.FullName} (#{patientId})" : $"пацієнт #{patientId}";
    }

    private string DescribeDoctor(int doctorId)
    {
        Doctor d = _clinic.Doctors.FindById(doctorId);
        return d != null ? $"{d.FullName} (#{doctorId})" : $"лікар #{doctorId}";
    }
}
