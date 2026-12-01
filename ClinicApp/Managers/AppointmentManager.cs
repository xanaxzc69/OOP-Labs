using System;
using ClinicApp.Events;
using ClinicApp.Interfaces;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 6. Менеджер записів.
// Отримує посилання на PatientManager і DoctorManager через конструктор —
// це дозволяє валідувати ID при записі та відображати імена замість чисел.
public class AppointmentManager
{
    private const int MaxAppointments = 500;

    private Appointment[] _appointments = new Appointment[MaxAppointments];
    private int _count = 0;

    private PatientManager _patients;
    private DoctorManager _doctors;

    // ---------- Задача 1 (Lab13). Подія ----------
    //
    // Менеджер більше не зобов'язаний знати, кого цікавить створення
    // запису. Він лише оголошує: «це сталося». Хто завгодно може
    // підписатися через += і відписатися через -=, нічого не змінюючи
    // в самому менеджері.
    //
    // Слово event робить поле захищеним: ззовні класу дозволені лише
    // += і -=. Присвоїти = null або викликати подію напряму не можна,
    // тому випадково стерти всіх підписників неможливо.
    public event EventHandler<AppointmentEventArgs> AppointmentBooked;

    // Задача 2 (Lab13). Решта подій менеджера записів.
    //
    // UrgentAppointmentBooked піднімається ДОДАТКОВО до AppointmentBooked:
    // терміновий запис — це теж запис, тому підписники, яким байдуже на
    // терміновість, отримають його через загальну подію, а ті, кому
    // терміновість важлива, підпишуться ще й на цю.
    public event EventHandler<AppointmentEventArgs> UrgentAppointmentBooked;
    public event EventHandler<AppointmentEventArgs> AppointmentCancelled;
    public event EventHandler<AppointmentEventArgs> AppointmentCompleted;

    public int Count => _count;

    // Задача 3. Індексатор — доступ до запису за порядковим номером
    public Appointment this[int index]
    {
        get
        {
            if (index < 0 || index >= _count) return null;
            return _appointments[index];
        }
    }

    // Зберігаємо посилання на вже існуючі менеджери (нових не створюємо)
    public AppointmentManager(PatientManager patients, DoctorManager doctors)
    {
        _patients = patients;
        _doctors = doctors;
    }

    // ---------- Створення запису з валідацією ----------
    // Задача 3: звичайний прийом тепер створюється підкласом RegularAppointment
    public bool Book(int patientId, int doctorId, DateTime scheduledAt, int durationMinutes = 30)
    {
        if (!CanBook(patientId, doctorId)) return false;

        return Register(new RegularAppointment(patientId, doctorId, scheduledAt, durationMinutes));
    }

    // Терміновий прийом із причиною терміновості
    public bool BookUrgent(int patientId, int doctorId, DateTime scheduledAt,
                           string urgencyNote = "", int durationMinutes = 30)
    {
        if (!CanBook(patientId, doctorId)) return false;

        UrgentAppointment appointment = new UrgentAppointment(patientId, doctorId, scheduledAt,
                                                              urgencyNote, durationMinutes);
        if (!Register(appointment)) return false;

        // Задача 2 (Lab13): друга, вужча подія. Register уже підняв
        // загальну AppointmentBooked, тут додаємо сигнал про терміновість
        // і передаємо причину в Notes посилки.
        UrgentAppointmentBooked?.Invoke(this, new AppointmentEventArgs(
            appointment.Id,
            appointment.PatientId,
            appointment.DoctorId,
            appointment.ScheduledAt,
            appointment.UrgencyNote));

        return true;
    }

    // Консультація спеціаліста із темою консультації
    public bool BookSpecialist(int patientId, int doctorId, DateTime scheduledAt,
                               string consultationTopic = "", int durationMinutes = 30)
    {
        if (!CanBook(patientId, doctorId)) return false;

        return Register(new SpecialistAppointment(patientId, doctorId, scheduledAt, consultationTopic, durationMinutes));
    }

    // Перевірки однакові для всіх трьох методів, тому зібрані в одному місці
    private bool CanBook(int patientId, int doctorId)
    {
        if (_patients.FindById(patientId) == null)
        {
            Console.WriteLine($"Помилка: пацієнта з ID {patientId} не знайдено.");
            return false;
        }

        if (_doctors.FindById(doctorId) == null)
        {
            Console.WriteLine($"Помилка: лікаря з ID {doctorId} не знайдено.");
            return false;
        }

        if (_count == MaxAppointments)
        {
            Console.WriteLine($"Помилка: досягнуто ліміт у {MaxAppointments} записів.");
            return false;
        }

        return true;
    }

    // Метод приймає базовий тип, тому однаково кладе в масив будь-який вид прийому
    private bool Register(Appointment appointment)
    {
        _appointments[_count++] = appointment;

        Patient patient = _patients.FindById(appointment.PatientId);
        Doctor doctor = _doctors.FindById(appointment.DoctorId);
        Console.WriteLine($"Запис [{appointment.Id}] створено: {appointment.GetDescription()} | " +
                          $"{patient.FullName} → {doctor.FullName} о " +
                          $"{appointment.ScheduledAt.ToString("dd.MM.yyyy HH:mm")} | {appointment.GetCost()} грн");

        // Задача 1 (Lab13): подія піднімається саме тут, бо Register —
        // спільна точка для Book, BookUrgent і BookSpecialist. Один виклик
        // покриває всі три види прийому, і лише після успішного створення.
        RaiseAppointmentBooked(appointment);

        return true;
    }

    // Безпечне підняття події.
    //
    // ?.Invoke — це перевірка «чи є хоч один підписник» і виклик в одному
    // операторі. Без знака питання подія без підписників дорівнює null,
    // і виклик впав би з NullReferenceException.
    //
    // sender — це об'єкт, який підняв подію, тобто сам менеджер (this).
    private void RaiseAppointmentBooked(Appointment appointment)
    {
        AppointmentBooked?.Invoke(this, new AppointmentEventArgs(
            appointment.Id,
            appointment.PatientId,
            appointment.DoctorId,
            appointment.ScheduledAt,
            appointment.Notes));
    }

    // ---------- Пошук ----------

    // Лінійний пошук у _appointments
    private Appointment FindById(int id)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].Id == id)
            {
                return _appointments[i];
            }
        }
        return null;
    }

    public Appointment[] GetAll()
    {
        Appointment[] result = new Appointment[_count];
        for (int i = 0; i < _count; i++)
        {
            result[i] = _appointments[i];
        }
        return result;
    }

    // Усі Get-методи — двопрохідний патерн: рахуємо, потім заповнюємо масив точного розміру
    public Appointment[] GetByPatient(int patientId)
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].PatientId == patientId) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].PatientId == patientId) result[index++] = _appointments[i];
        }
        return result;
    }

    public Appointment[] GetByDoctor(int doctorId)
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].DoctorId == doctorId) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].DoctorId == doctorId) result[index++] = _appointments[i];
        }
        return result;
    }

    public Appointment[] GetByDate(DateTime date)
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].ScheduledAt.Date == date.Date) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].ScheduledAt.Date == date.Date) result[index++] = _appointments[i];
        }
        return result;
    }

    // Задача 4. Перевантаження GetByDate: три числа замість DateTime.
    // Щоб не дублювати логіку, викликаємо вже існуючий варіант.
    public Appointment[] GetByDate(int year, int month, int day)
    {
        return GetByDate(new DateTime(year, month, day));
    }

    public Appointment[] GetUpcoming()
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].IsUpcoming) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].IsUpcoming) result[index++] = _appointments[i];
        }
        return result;
    }

    // ---------- Задача 2. Споживач контракту ICancellable ----------

    // Метод нічого не знає про Appointment — лише про те, що кожен елемент
    // масиву можна спробувати скасувати. Завтра сюди можна передати
    // масив будь-яких інших об'єктів, які підписали цей контракт.
    //
    // Задача 2 (Lab13): метод перестав бути статичним. Подія —
    // це член екземпляра, і статичний метод не може її підняти.
    // Робота з контрактом ICancellable при цьому збереглася: масив
    // як приймав будь-які «скасовувані» об'єкти, так і приймає.
    public int CancelAll(ICancellable[] items, string reason = "")
    {
        if (items == null) return 0;

        int cancelled = 0;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == null) continue;
            if (!items[i].Cancel(reason)) continue;

            cancelled++;

            // Подія описує саме запис на прийом, тому піднімаємо її лише
            // тоді, коли скасований об'єкт справді є записом
            if (items[i] is Appointment appointment)
            {
                RaiseCancelled(appointment);
            }
        }
        return cancelled;
    }

    // ---------- Задача 4. Вибірки за видом прийому ----------
    // Масив зберігає базовий тип, тому реальний тип перевіряємо оператором is

    public Appointment[] GetUrgent()
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is UrgentAppointment) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is UrgentAppointment) result[index++] = _appointments[i];
        }
        return result;
    }

    public Appointment[] GetSpecialist()
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is SpecialistAppointment) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is SpecialistAppointment) result[index++] = _appointments[i];
        }
        return result;
    }

    public Appointment[] GetRegular()
    {
        int matches = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is RegularAppointment) matches++;
        }

        Appointment[] result = new Appointment[matches];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is RegularAppointment) result[index++] = _appointments[i];
        }
        return result;
    }

    // ---------- Зміна статусу (делегуємо об'єкту Appointment) ----------

    public bool Cancel(int id, string reason = "")
    {
        Appointment appointment = FindById(id);
        if (appointment == null)
        {
            return false;
        }

        if (!appointment.Cancel(reason))
        {
            return false;   // подію не піднімаємо: дія не вдалася
        }

        RaiseCancelled(appointment);
        return true;
    }

    public bool Complete(int id)
    {
        Appointment appointment = FindById(id);
        if (appointment == null)
        {
            return false;
        }

        if (!appointment.Complete())
        {
            return false;
        }

        AppointmentCompleted?.Invoke(this, ToArgs(appointment));
        return true;
    }

    // Скасування піднімається з двох місць — Cancel і CancelAll, —
    // тому підняття винесено в спільний метод
    private void RaiseCancelled(Appointment appointment)
    {
        AppointmentCancelled?.Invoke(this, ToArgs(appointment));
    }

    // Збирання посилки з даними запису. Для скасованого запису в Notes
    // уже лежить причина, яку записав Appointment.Cancel.
    private static AppointmentEventArgs ToArgs(Appointment appointment)
    {
        return new AppointmentEventArgs(
            appointment.Id,
            appointment.PatientId,
            appointment.DoctorId,
            appointment.ScheduledAt,
            appointment.Notes);
    }

    // ---------- Вивід з іменами замість ID ----------

    public void DisplayAppointment(Appointment a)
    {
        Patient patient = _patients.FindById(a.PatientId);
        Doctor doctor = _doctors.FindById(a.DoctorId);

        string patientName = patient != null ? patient.FullName : $"Пацієнт #{a.PatientId}";
        string doctorName = doctor != null ? doctor.FullName : $"Лікар #{a.DoctorId}";

        // Опис і вартість бере сам об'єкт: цей код не знає, який це вид прийому
        string line = $"[{a.Id}] {a.GetDescription()} | {patientName} → {doctorName} | " +
                      $"{a.ScheduledAt.ToString("dd.MM.yyyy HH:mm")}–{a.EndsAt.ToString("HH:mm")} | " +
                      $"{a.Status} | {a.GetCost()} грн";
        if (a.Notes.Length > 0)
        {
            line += " | " + a.Notes;
        }
        Console.WriteLine(line);
    }

    public void DisplayList(Appointment[] list)
    {
        if (list.Length == 0)
        {
            Console.WriteLine("Записів не знайдено.");
            return;
        }
        for (int i = 0; i < list.Length; i++)
        {
            DisplayAppointment(list[i]);
        }
    }
}
