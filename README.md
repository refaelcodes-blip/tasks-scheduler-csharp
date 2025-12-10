<<<<<<< HEAD
# tasks-scheduler-csharp
# Tasks Scheduler (C# Desktop App)
=======
# Tasks Scheduler (C# Desktop App)

A lightweight personal task & reminder manager that I use every single day.  
It helps to keep track of tasks, deadlines and small timed reminders much faster and simpler than built-in Windows tools or online services.

---

## Features

### Main window
The main window displays a list of all tasks and reminders in a simple table:

- **Date & Time** – when the reminder should fire  
- **Category** – task group (e.g. Work, Home, Study, etc.)  
- **Description** – what exactly needs to be done

On the top toolbar there are five main buttons:

- **NEW TASK** – create a new reminder  
- **EDIT** – edit the selected reminder  
- **DELETE** – delete the selected reminder  
- **CATEGORY** – manage categories (add / remove)  
- **HTML** – export the current task list as an HTML file and open it in the browser

---

## Creating and editing tasks

When you click **NEW TASK**, the *task editor* window opens:

- **DATE TIME** – choose an exact date and time when the reminder should go off  
- **CATEGORY** – select a category from the dropdown list  
- **DESCRIPTION** – free-text description of the task or reminder  

There is also a **TIMER** radio button:

- If **TIMER** is checked, you can set a relative delay:  
  - **Hours** and **Minutes** fields on the right  
  - After this time interval passes, the reminder will fire  
- If **TIMER** is NOT checked, the app uses the absolute **DATE TIME** value.

When you click **EDIT**, the same window opens, but it is pre-filled with the data from the selected task row in the main list.

---

## Managing categories

Clicking **CATEGORY** opens a dedicated window where you can:

- Add new categories
- Remove existing ones

Categories help to group tasks by area of life or type of activity.

---

## HTML export

Clicking **HTML** generates a simple, readable HTML file with all current tasks and opens it in the default browser.  

This is useful if you want to:

- Print the task list  
- Save a snapshot of your current plan  
- Share the list with someone else

---

## Why I built it

I originally wrote this project in C# as a personal tool.  
Over time it became my main daily planner:

- I create and edit tasks many times a day  
- I rely on it for all my reminders  
- For me, it’s more practical than any online service or standard Windows tools

This repository contains the **full source code** and (optionally) the **executable**, so you can:

- Use it as a ready-made desktop reminder tool  
- Study the C# implementation  
- Extend and adapt it to your own workflow

---

## Technology stack

- **Language:** C#  
- **Platform:** .NET (Windows desktop application)  
- **UI:** classic Windows forms with multiple windows (main list, task editor, category manager, HTML export)

---

## Getting started

1. Clone or download this repository.  
2. Open the solution in **Visual Studio**.  
3. Restore NuGet packages if necessary.  
4. Build the solution.  
5. Run the application.

You can also run the pre-built executable from the `bin` / `release` folder (if included).

---

## For Upwork portfolio

This project is part of my developer portfolio and demonstrates:

- **Desktop development in C#/.NET** – complete Windows Forms application with multiple windows (main list, task editor, category manager).  
- **Practical UX for everyday use** – the app is designed around my own daily workflow and is used as my primary personal planner.  
- **Work with time and timers** – support for both absolute date/time reminders and relative timers (hours/minutes).  
- **Data presentation & export** – tasks are displayed in a clear table and can be exported to an HTML report for printing or sharing.  

For potential clients, this project shows that I can:

- Design and implement a full desktop solution from scratch.  
- Build a clear and minimal UI focused on real daily usage.  
- Add “quality of life” features such as categories and HTML export.  

If you are looking for a developer to build or improve desktop tools, task managers, reminder systems or internal utilities for your business, this project is a practical example of my approach and coding style.

---

## Possible extensions

Some ideas for future improvements:

- Sound notifications or custom alert dialogs  
- Recurring tasks (daily / weekly / monthly)  
- Backup & restore of the task list  
- Synchronization with cloud storage

Feel free to fork the project and experiment.
>>>>>>> 372453d (Initial commit)
# tasks-scheduler-csharp
