using System;

namespace ClinicApp.Events;

// Задача 2 (Lab13). Посилка з даними про пацієнта.
// Склад полів той самий за змістом, що й в AppointmentEventArgs:
// лише те, що описує «що сталося», без посилання на сам об'єкт.
// Підписник отримує копію даних і не може зіпсувати пацієнта в картотеці.
public class PatientEventArgs : EventArgs
{
    public int PatientId { get; }
    public string FullName { get; }

    public PatientEventArgs(int patientId, string fullName)
    {
        PatientId = patientId;
        FullName = fullName;
    }
}
