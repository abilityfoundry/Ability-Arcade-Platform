using System;
using System.Collections.Generic;


[System.Serializable]
public class AddOn
{
    public string id;
    public string name;
   
}

[System.Serializable]
public class Option
{
    public string id;
    public string unicode;
    public string name;
    public List<Option> subOptions = new List<Option>();
    public List<AddOn> addOns = new List<AddOn>();
    
}

[System.Serializable]
public class Category
{
    public string id;
    public string unicode;
    public string name;
    public List<Option> options = new List<Option>();
   
   
}

[System.Serializable]
public class AACData
{
    public List<Category> categories = new List<Category>();
    public string SaveTime; 
}
