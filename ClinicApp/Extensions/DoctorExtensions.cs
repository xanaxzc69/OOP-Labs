using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Задача 2 (Lab15). Методи розширення для колекцій лікарів.
public static class DoctorExtensions
{
    public static IEnumerable<Doctor> BySpeciality(this IEnumerable<Doctor> source, Speciality speciality)
    {
        return source.Where(d => d.Speciality == speciality);
    }

    // Доступність рахує графік лікаря — WorkSchedule.IsNow
    public static IEnumerable<Doctor> Available(this IEnumerable<Doctor> source)
    {
        return source.Where(d => d.IsAvailableNow);
    }

    public static IEnumerable<Doctor> WithAppointments(this IEnumerable<Doctor> source,
                                                       IEnumerable<Appointment> appointments)
    {
        Appointment[] all = appointments.ToArray();

        return source.Where(d => all.Any(a => a.DoctorId == d.Id));
    }
}
