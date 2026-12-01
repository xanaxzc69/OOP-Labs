using System;
using System.IO;
using System.Text;
using ClinicApp.Events;
using ClinicApp.Models;

namespace ClinicApp.Utils;

// Задача 4 (Lab13). Третій підписник — статистика сеансу.
//
// Два попередні слухачі реагували кожен у своїй зоні: журнал писав у
// файл, генератор паспортів створював документ. Цей клас показує інше:
// реакція на подію однієї підсистеми може зачіпати зовсім іншу.
//
// Скасування прийому піднімає AppointmentManager, а черга очікування
// живе в Clinic і про записи нічого не знає. Менеджери так і лишаються
// незнайомими між собою — зв'язок між ними проходить через подію.
public class SessionEventTracker
{
    private readonly Clinic _clinic;

    public SessionEventTracker(Clinic clinic)
    {
        _clinic = clinic;
    }

    // ---------- Лічильники ----------
    //
    // private set: ззовні статистику можна прочитати, але не підправити.
    // Єдиний спосіб змінити число — щоб у системі справді сталася подія.

    public int PatientsAdded { get; private set; }
    public int AppointmentsBooked { get; private set; }
    public int UrgentAppointments { get; private set; }
    public int AppointmentsCancelled { get; private set; }
    public int AppointmentsCompleted { get; private set; }
    public int PaymentsReceived { get; private set; }
    public int PlansCompleted { get; private set; }

    // Скільки всього подій зафіксовано за сеанс
    public int TotalEvents => PatientsAdded + AppointmentsBooked + UrgentAppointments
                            + AppointmentsCancelled + AppointmentsCompleted
                            + PaymentsReceived + PlansCompleted;

    // ---------- Обробники ----------

    public void OnPatientAdded(object sender, PatientEventArgs e)
        => PatientsAdded++;

    public void OnAppointmentBooked(object sender, AppointmentEventArgs e)
        => AppointmentsBooked++;

    public void OnUrgentAppointmentBooked(object sender, AppointmentEventArgs e)
        => UrgentAppointments++;

    public void OnAppointmentCompleted(object sender, AppointmentEventArgs e)
        => AppointmentsCompleted++;

    public void OnPaymentReceived(object sender, PaymentEventArgs e)
        => PaymentsReceived++;

    public void OnPlanCompleted(object sender, TreatmentPlanEventArgs e)
        => PlansCompleted++;

    // Єдиний обробник, який робить більше, ніж рахує.
    //
    // Скасований прийом означає вільний слот, а отже, є сенс подивитися
    // на чергу очікування. Жодної прямої залежності між менеджером
    // записів і чергою при цьому не виникає: менеджер лише повідомив,
    // що запис скасовано, а рішення «подивитися в чергу» ухвалив
    // сторонній слухач.
    public void OnAppointmentCancelled(object sender, AppointmentEventArgs e)
    {
        AppointmentsCancelled++;

        // Peek, а не Dequeue: ми лише дивимося, хто наступний.
        // Рішення про виклик пацієнта ухвалює людина в реєстратурі.
        if (!_clinic.WaitingRoom.IsEmpty)
        {
            Patient next = _clinic.WaitingRoom.Peek();
            Console.WriteLine($"[ЧЕРГА] Слот звільнився. Наступний: {next.FullName}");
        }
    }

    // ---------- Підсумок ----------
    //
    // Рядки підсумку складаються один раз і використовуються двічі:
    // для консолі та для файлу. Інакше два варіанти тексту рано чи
    // пізно розійшлися б між собою.
    private string[] BuildSummary()
    {
        return new string[]
        {
            "=== Підсумок сеансу ===",
            $"Сформовано: {DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss")}",
            "----------------------------------------",
            $"Додано пацієнтів:        {PatientsAdded}",
            $"Створено записів:        {AppointmentsBooked}",
            $"  з них термінових:      {UrgentAppointments}",
            $"Скасовано записів:       {AppointmentsCancelled}",
            $"Завершено прийомів:      {AppointmentsCompleted}",
            $"Оплат отримано:          {PaymentsReceived}",
            $"Завершено планів:        {PlansCompleted}",
            "----------------------------------------",
            $"Усього подій:            {TotalEvents}"
        };
    }

    public void PrintSummary()
    {
        string[] lines = BuildSummary();

        Console.WriteLine();
        for (int i = 0; i < lines.Length; i++)
        {
            Console.WriteLine(lines[i]);
        }
    }

    public void SaveSummary(string path = "session_summary.txt")
    {
        string[] lines = BuildSummary();

        // Перезапис, а не дописування: це підсумок одного сеансу
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            for (int i = 0; i < lines.Length; i++)
            {
                writer.WriteLine(lines[i]);
            }
        }
    }
}
