using System;
using System.Collections.Generic;

namespace ClinicApp.Utils;

// Задача 3 (Lab12). Підсумок імпорту.
//
// Клас існує, щоб імпорт міг повернути не одне число, а повну картину:
// скільки рядків пройшло, скільки відхилено і чому саме кожен із них.
// Лічильники мають private set — змінити їх ззовні не можна, тільки
// через AddSuccess і AddError, тому кількість помилок завжди дорівнює
// кількості пропущених рядків.
public class ImportResult
{
    private readonly List<string> _errors = new List<string>();

    public int Imported { get; private set; }

    public int Skipped { get; private set; }

    // Назовні список віддається лише для читання: сторонній код може
    // переглянути помилки, але не може їх дописати чи стерти.
    public IReadOnlyList<string> Errors => _errors;

    public void AddSuccess()
    {
        Imported++;
    }

    // Номер рядка потрібен, щоб користувач міг відкрити CSV і відразу
    // знайти проблемне місце, а не шукати його вручну.
    public void AddError(int lineNumber, string reason)
    {
        Skipped++;
        _errors.Add($"Рядок {lineNumber}: {reason}");
    }

    public void Print()
    {
        Console.WriteLine($"Імпортовано: {Imported} | Пропущено: {Skipped}");
        for (int i = 0; i < _errors.Count; i++)
        {
            Console.WriteLine("  " + _errors[i]);
        }
    }
}
