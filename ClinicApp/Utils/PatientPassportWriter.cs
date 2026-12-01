using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ClinicApp.Events;
using ClinicApp.Models;

namespace ClinicApp.Utils;

// Задача 3 (Lab13). Другий незалежний підписник.
//
// Нова вимога замовника — «генеруйте паспорт пацієнта при реєстрації,
// після кожного завершеного прийому і завершеного плану лікування» —
// реалізована ОДНИМ новим класом. Жоден менеджер і Program.cs не
// змінюються: потрібні події вже піднімаються, залишилося лише
// підписати нового слухача.
//
// У цьому й сенс патерна «видавець — передплатник»: нова поведінка
// додається новим класом, а не правками в старих.
public class PatientPassportWriter
{
    private readonly Clinic _clinic;
    private readonly string _directory;

    public PatientPassportWriter(Clinic clinic, string directory = "patients")
    {
        _clinic = clinic;
        _directory = directory;

        // Теку створюємо один раз при створенні об'єкта, а не перед
        // кожним записом: вона потрібна в будь-якому разі
        Directory.CreateDirectory(_directory);
    }

    // ---------- Три входи, одна дія ----------
    //
    // Три різні події ведуть до однієї й тієї самої роботи, тому
    // обробники не містять логіки взагалі: кожен лише дістає з посилки
    // номер пацієнта і передає його у спільний метод. Дублювати
    // генерацію тричі означало б тричі її й виправляти.

    public void OnPatientAdded(object sender, PatientEventArgs e)
        => WritePassport(e.PatientId);

    public void OnAppointmentCompleted(object sender, AppointmentEventArgs e)
        => WritePassport(e.PatientId);

    public void OnPlanCompleted(object sender, TreatmentPlanEventArgs e)
        => WritePassport(e.PatientId);

    // ---------- Генерація документа ----------
    //
    // Паспорт — це знімок поточного стану пацієнта, а не журнал, тому
    // файл перезаписується цілком (append = false). Інакше після
    // третього прийому в ньому лежали б три застарілі копії підряд.
    private void WritePassport(int patientId)
    {
        Patient patient = _clinic.Patients.FindById(patientId);

        // Ранній вихід: якщо пацієнта немає, не створюємо порожній файл
        if (patient == null)
        {
            return;
        }

        string path = Path.Combine(_directory, $"passport_{patient.Id}.txt");

        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            WriteHeader(writer, patient);
            WriteMedicalRecords(writer, patient.Id);
            WriteAppointments(writer, patient.Id);
            WriteTreatmentPlans(writer, patient.Id);
            WriteBilling(writer, patient.Id);
        }
    }

    private static void WriteHeader(StreamWriter writer, Patient patient)
    {
        writer.WriteLine($"=== Паспорт пацієнта #{patient.Id} ===");
        writer.WriteLine($"Згенеровано: {DateTime.Now.ToString("dd.MM.yyyy HH:mm")}");
        writer.WriteLine();
        writer.WriteLine($"Ім'я: {patient.FullName}");
        writer.WriteLine($"Дата народження: {patient.DateOfBirth.ToString("dd.MM.yyyy")} " +
                         $"({ClinicFormatter.FormatAge(patient.Age)})");
        writer.WriteLine($"Група крові: {ClinicFormatter.FormatBloodType(patient.BloodType)}   " +
                         $"Телефон: {ClinicFormatter.FormatPhone(patient.Phone)}");
    }

    // Медичні записи зберігаються в одному масиві базового типу, тому
    // розбиваємо їх за реальним типом через is зі змінною. Три окремі
    // проходи читаються простіше, ніж один прохід із трьома списками.
    private void WriteMedicalRecords(StreamWriter writer, int patientId)
    {
        MedicalRecord[] records = _clinic.MedicalRecords.GetByPatient(patientId);

        writer.WriteLine();
        writer.WriteLine("-- Діагнози --");
        for (int i = 0; i < records.Length; i++)
        {
            if (records[i] is Diagnosis diagnosis)
            {
                writer.WriteLine(diagnosis.GetSummary());
            }
        }

        writer.WriteLine("-- Аналізи --");
        for (int i = 0; i < records.Length; i++)
        {
            if (records[i] is LabResult labResult)
            {
                writer.WriteLine(labResult.GetSummary());
            }
        }

        writer.WriteLine("-- Рецепти --");
        for (int i = 0; i < records.Length; i++)
        {
            if (records[i] is Prescription prescription)
            {
                writer.WriteLine(prescription.GetSummary());
            }
        }
    }

    private void WriteAppointments(StreamWriter writer, int patientId)
    {
        Appointment[] appointments = _clinic.Appointments.GetByPatient(patientId);

        writer.WriteLine();
        writer.WriteLine("-- Записи --");
        for (int i = 0; i < appointments.Length; i++)
        {
            Appointment a = appointments[i];
            writer.WriteLine($"[{a.Id}] {a.GetDescription()} | " +
                             $"{a.ScheduledAt.ToString("dd.MM.yyyy HH:mm")} | " +
                             $"{a.Status} | {a.GetCost().ToString("F2")} грн");
        }
    }

    private void WriteTreatmentPlans(StreamWriter writer, int patientId)
    {
        List<TreatmentPlan> plans = _clinic.TreatmentPlans.GetByPatient(patientId);

        writer.WriteLine();
        writer.WriteLine("-- Плани лікування --");
        for (int i = 0; i < plans.Count; i++)
        {
            TreatmentPlan plan = plans[i];
            writer.WriteLine($"[{plan.Id}] {plan.Diagnosis} | {plan.DurationDays} днів | {plan.Status}");
        }
    }

    private void WriteBilling(StreamWriter writer, int patientId)
    {
        writer.WriteLine();
        writer.WriteLine($"Заборгованість: {_clinic.Billing.GetPatientDebt(patientId).ToString("F2")} грн");
    }
}
