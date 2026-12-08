namespace BlacksmithMap.Days
{
    // Something that changes when a new day starts: trees grow back, rocks get their ore again,
    // the pay arrives. Register with DayCycle to be called.
    public interface IDailyReset
    {
        void NewDay();
    }
}
