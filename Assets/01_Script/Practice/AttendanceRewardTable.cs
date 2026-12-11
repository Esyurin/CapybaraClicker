using System;
using System.Collections.Generic;

[Serializable]
public class AttendanceRewardDTO
{
    public int day;
    public string type;
    public int amount;
}

[Serializable]
public class AttendanceRewardTable
{
    public List<AttendanceRewardDTO> rewards;
}
