using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 5 (Lab15). Фасад «фільтр -> дія».
//
// AppointmentFilter знає, як відбирати. AppointmentProcessor знає,
// як обробляти. Але між собою вони не пов'язані, і кожен, хто хоче
// «спершу відібрати, потім обробити», мусить складати цей порядок
// сам і не помилитися в ньому.
//
// Фасад ховає обидва об'єкти за простим інтерфейсом: опиши умови,
// опиши дії, запусти. Власної логіки в нього немає взагалі — він
// лише делегує роботу своїм двом полям. У цьому й суть патерна:
// не нова поведінка, а простіший вхід до наявної.
public class AppointmentPipeline
{
    private readonly AppointmentFilter _filter;
    private readonly AppointmentProcessor _processor;

    public AppointmentPipeline()
    {
        _filter = new AppointmentFilter();
        _processor = new AppointmentProcessor();
    }

    // Умова йде у фільтр
    public AppointmentPipeline Filter(Func<Appointment, bool> predicate)
    {
        _filter.Add(predicate);
        return this;
    }

    // Дія йде в процесор
    public AppointmentPipeline Then(Action<Appointment> action)
    {
        _processor.Run(action);
        return this;
    }

    // Запуск: відібрати, обробити, повернути кількість оброблених.
    //
    // ToArray() тут обов'язковий, і не для краси. LINQ лінивий:
    // результат Where — це не готовий список, а рецепт, який
    // обчислюється під час кожного перебору. Без матеріалізації
    // фільтр відпрацював би ДВІЧІ — один раз для процесора, другий
    // раз для підрахунку кількості. На великих даних це подвійна
    // робота, а якщо в умові є щось із побічним ефектом — ще й
    // подвійні наслідки.
    public int Execute(IEnumerable<Appointment> source)
    {
        if (source == null) return 0;

        Appointment[] selected = _filter.Apply(source).ToArray();

        _processor.Execute(selected);

        return selected.Length;
    }

    // Пайплайн живе довго (він — властивість клініки), тому між
    // запусками його треба очищати, інакше умови й дії попереднього
    // запуску накладуться на наступний.
    public void Reset()
    {
        _filter.Reset();
        _processor.Clear();
    }
}
