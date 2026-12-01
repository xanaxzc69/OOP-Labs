using System;

namespace ClinicApp.Events;

// Задача 2 (Lab13). Посилка з даними про оплату.
// Сума — decimal, бо це гроші: double тут неприпустимий через
// похибки двійкового представлення дробів.
public class PaymentEventArgs : EventArgs
{
    public int AppointmentId { get; }
    public decimal Amount { get; }

    public PaymentEventArgs(int appointmentId, decimal amount)
    {
        AppointmentId = appointmentId;
        Amount = amount;
    }
}
