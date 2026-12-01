using System;

namespace ClinicApp.Events;

// Задача 1 (Lab13). «Посилка» з даними про подію запису на прийом.
//
// Навіщо окремий клас, а не передача полів параметрами: подія оголошена
// типом EventHandler<T>, тобто обробник завжди має сигнатуру
// (object sender, T e). Усі дані про те, що сталося, їдуть усередині e.
// Завтра до події можна додати ще одне поле — і жоден підписник не
// зламається, бо сигнатура обробника не зміниться.
//
// Усі властивості лише для читання: підписник не повинен мати змоги
// підправити посилку, яку після нього отримають інші підписники.
public class AppointmentEventArgs : EventArgs
{
    public int AppointmentId { get; }
    public int PatientId { get; }
    public int DoctorId { get; }
    public DateTime ScheduledAt { get; }
    public string Notes { get; }

    // Notes має значення за замовчуванням: запис цілком може бути без приміток
    public AppointmentEventArgs(int appointmentId, int patientId, int doctorId,
                                DateTime scheduledAt, string notes = "")
    {
        AppointmentId = appointmentId;
        PatientId = patientId;
        DoctorId = doctorId;
        ScheduledAt = scheduledAt;
        Notes = notes;
    }
}
