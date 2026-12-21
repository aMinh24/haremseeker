using System.Collections.Generic;
using System;
using System.Linq;

[Serializable]
public class StartProductionFromBlackSmith
{
    public string resourceId;
    public int quantity;
    public DateTime startTime;
    public DateTime endTime;
    public List<RequiredResourceProduction> resourceProductions;

   
}


[Serializable]
public class RequiredResourceProduction
{
    public string resourceId;
    public int quantity;
    public int requirement;
    
}