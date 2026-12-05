<p align="center">
  <br />
<a>
    <img src="http://img.shields.io/badge/License-MIT-green.svg?style=flat"/> </a> 
<a> 
<a>
    <img src="https://img.shields.io/nuget/dt/WinWizard.svg"/> </a> 
<a> 
<a>
    <img src="https://img.shields.io/nuget/v/WinWizard.svg"/> </a> 
<a> 
<a>
    <img src="https://img.shields.io/badge/Platform-Windows-red?style=flat"/> </a> 
<a> 
<a>
    <img src="https://img.shields.io/badge/Version-1.0.0-yellow?style=flat"/> </a> 
<a> 
<a>
    <img src="https://img.shields.io/badge/Twitter-@shadudiix-blue.svg?style=flat"/> </a> 
<a> 
</p>

# WinWizard

A lightweight, designer-friendly **Wizard control** for **Windows Forms** on **.NET 8 and later**.

Drop it on a form, add pages visually, and get Next / Previous / Abort / Finalize navigation, cancellable navigation events, reactive helpers, and optional **branching flows** driven by page groups.
  
## Why WinWizard?

Windows Forms still powers a huge number of desktop apps, but there is no built-in Wizard control, and the options that exist were built for .NET Framework and stopped working with the modern Visual Studio designer. 

With the move to the out-of-process WinForms designer on .NET 8+, most older third-party wizard controls no longer load, or lose their design-time experience (no Smart Tags, no page editing, no drag and drop).

I could not find a wizard control that works with the new Visual Studio designer, so I built **WinWizard**: a control made for .NET 8+ with full design-time support from day one.

## Features

- Visual Studio designer support: Smart Tag with **Add page**, **Remove page**, and a **View** dropdown to switch between pages
- Each page has a painted header with **title**, **subtitle**, and **icon**, plus a content area for any child controls
-  **Linear** topology (1 → 2 → 3) and **Branching** topology (common pages, then a group chosen at runtime)
- Cancellable `NextButtonPressed` and `PreviousButtonPressed` events
- Footer buttons rendered with native visual styles, with customizable labels and size
- Optional **Abort** button
- Reactive (Rx) streams: `PageChangedObs`, `FinalizeButtonObs`, and `NextButtonEnabledObs` for validation-driven UIs
- Targets **.NET 8+** (Windows only)  

## Installation

```bash
dotnet  add  package  WinWizard
```

or with the Package Manager Console:

```powershell
Install-Package WinWizard
```
## Quick start

### 1. Add the control

After installing the package, `BaseWizard` appears in the Toolbox. Drag it onto a form, open its **Smart Tag**, and click **Add page** for each step. Drop your controls inside each `BaseWizardPage`.

Set the header of each page from the Properties window (`Title`, `SubTitle`, `Image`, `HeaderBackColor`, ...).

  

### 2. Handle events

```csharp
using WinWizard.Components.Wizard;
using WinWizard.Components.Wizard.Events;

public partial class SetupForm : Form
{
    public SetupForm()
    {
        InitializeComponent();

        wizard.NextButtonPressed += Wizard_NextButtonPressed;
        wizard.FinalizeButtonPressed += (s, e) => MessageBox.Show("Done!");
        wizard.OnPageChanged += (s, e) => Text = $"Step {e.PageIndex + 1}";
    }

    private void Wizard_NextButtonPressed(object? sender, NextButtonPressedEventArgs e)
    {
        // Block navigation if the current step is invalid
        if (e.CurrentPageIndex == 0 && string.IsNullOrWhiteSpace(nameTextBox.Text))
        {
            e.Cancel = true;
            MessageBox.Show("Please enter a name.");
        }
    }
}
```

  

### 3. Validation-driven "Next" button

Push `true` / `false` into `NextButtonEnabledObs` to enable or disable the Next button:

```csharp
nameTextBox.TextChanged += (s, e) => wizard.NextButtonEnabledObs.OnNext(!string.IsNullOrWhiteSpace(nameTextBox.Text));
```

### 4. Reactive streams

```csharp
using  System.Reactive.Linq;

wizard.PageChangedObs.Subscribe(index  =>  Debug.WriteLine($"Now on page {index}"));
wizard.FinalizeButtonObs.Subscribe(_  =>  SaveSettings());
```

## Branching flows

Set `TopologyFlow` to `Branching` to split the wizard into **common pages** followed by **group pages**.

1. Set `TopologyFlow = Branching`.
2. Add groups through the **Groups** collection editor in the Properties window.
3. For each group page, set its **Target Group** property. Pages with no group are common pages.
4. At runtime, choose the path by setting `ActiveGroup` (usually from the last common page):

```csharp
radioInstallTypical.CheckedChanged += (s, e) =>  wizard.ActiveGroup = typicalGroup;
radioInstallCustom.CheckedChanged += (s, e) =>  wizard.ActiveGroup = customGroup;
```

  

Rules to keep in mind:

- Common pages (no group) must come **first** in the `Pages` collection.
- Pages that belong to the same group must be **contiguous**.
-  `ActiveGroup` can only be set while `TopologyFlow` is `Branching`.

  

## API reference


### `BaseWizard`

  

| Member | Type | Description |
|---|---|---|
| `Pages` | `BaseWizardPageCollection` | The pages managed by the wizard. |
| `Groups` | `BaseWizardGroupCollection` | Groups used for branching navigation. |
| `TopologyFlow` | `BaseWizard.Topology` | `Linear` or `Branching`. |
| `ActiveGroup` | `BaseWizardGroup?` | The group to navigate into (Branching only). |
| `SelectedIndex` | `int?` | Index of the current page. |
| `SelectedPage` | `BaseWizardPage?` | The current page. |
| `ButtonSize` | `Size` | Size of the footer buttons. |
| `IsAbortActionVisible` | `bool` | Shows or hides the Abort button. |
| `PreviousActionLabel` | `string` | Text of the Previous button. |
| `NextActionLabel` | `string` | Text of the Next button. |
| `AbortActionLabel` | `string` | Text of the Abort button. |
| `CompletionActionLabel` | `string` | Text of the Next button on the last page. |
| `NextButtonState` | `bool` | Current enabled state of the Next button (read-only). |
| `NextButtonEnabledObs` | `IObserver<bool>` | Push a value to enable or disable Next. |
| `PageChangedObs` | `IObservable<int>` | Emits the new page index on every page change. |
| `FinalizeButtonObs` | `IObservable<Unit>` | Emits when Finalize is pressed. |

### Events

  

| Event | Args | Description |
|---|---|---|
| `NextButtonPressed` | `NextButtonPressedEventArgs` | Before moving forward. Set `Cancel = true` to block. Provides `CurrentPageIndex` and `NextPageIndex`. |
| `PreviousButtonPressed` | `PreviousButtonPressedEventArgs` | Before moving back. Set `Cancel = true` to block. Provides `CurrentPageIndex` and `PreviousPageIndex`. |
| `FinalizeButtonPressed` | `EventArgs` | The Next button was pressed on the last page. |
| `AbortButtonPressed` | `EventArgs` | The Abort button was pressed. |
| `OnPageChanged` | `PageChangedEventArgs` | The selected page changed (`PageIndex`). Not raised at design time. |


### `BaseWizardPage`

  

| Property | Type | Description |
|---|---|---|
| `Title` | `string` | Header title. |
| `SubTitle` | `string` | Header description. |
| `Image` | `Image?` | Header icon. |
| `HeaderBackColor` | `Color` | Header background color. |
| `TitleForeColor` | `Color` | Title text color. |
| `SubTitleForeColor` | `Color` | Subtitle text color. |
| `SeparatorColor` | `Color` | Line under the header. |
| `Group` | `BaseWizardGroup?` | Target group (Branching topology). |

### `BaseWizardGroup`

A logical group of pages. `Title` defaults to the component name (e.g. `baseWizardGroup1`).  

## Requirements

- Windows .NET 8.0 or later
- Visual Studio 2022 for design-time support

## A note on how this was built

All of the code in WinWizard is **human-written**. It was not generated by AI.
  
AI was used only for **documentation**: this README and the supporting docs. The behavior described here comes from the actual source code.

## To Infinity and beyond!

Bug reports, security reviews, and feature requests are highly appreciated. 

Feel free to open an issue or submit a pull request on GitHub.

## License

Distributed under the MIT License. See ``LICENSE`` for more information.

## Credits

### Copyright (©) 2024, Shady K. Maadawy, All rights reserved. 
 [@shadudiix](https://github.com/shadyelmaadawy)