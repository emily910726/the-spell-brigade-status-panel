param(
 [Parameter(Mandatory=$true)][string]$GameDirectory,
 [Parameter(Mandatory=$true)][string]$InputDll,
 [Parameter(Mandatory=$true)][string]$HelperDll,
 [Parameter(Mandatory=$true)][string]$OutputDll
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GameDirectory).Path
if((Get-FileHash -LiteralPath $InputDll).Hash -ne 'A044CFC1C1E9AFB94D2E7CB5B01A2E67E7164BA74262B3D14D3AA83EECE6D71F'){throw 'Expected the 0.4.1 main plugin from repository commit 9b4d62a.'}
Add-Type -Path "$game\BepInEx\core\Mono.Cecil.dll"
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($InputDll)
$h=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($HelperDll)
$mod=$a.MainModule
$helper=$h.MainModule.Types | Where-Object FullName -eq 'StatusPanelElements.PanelTabs'
$capture=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Capture'))
$reflow=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Reflow'))
$fit=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Fit'))
$snap=$mod.Types | Where-Object Name -eq 'Snapshot'
$panel=$mod.Types | Where-Object Name -eq 'PanelBehaviour'
$plugin=$mod.Types | Where-Object Name -eq 'Plugin'
$build=$snap.Methods | Where-Object Name -eq 'Build'
if($build.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq 'PanelTabs'}){throw 'Already has compact layout'}
$stats=($build.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Stfld' -and $_.Operand.Name -eq 'ps'} | Select-Object -First 1).Operand
$ret=$build.Body.Instructions[$build.Body.Instructions.Count-1]
$il=$build.Body.GetILProcessor()
foreach($ins in @(
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldloc_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$stats),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$capture)
)){$il.InsertBefore($ret,$ins)}
$layout=$panel.Methods | Where-Object Name -eq 'Layout'
$il=$layout.Body.GetILProcessor()
$signature=($layout.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'Signature'} | Select-Object -First 1)
$before=$signature.Previous
$data=$panel.Fields | Where-Object Name -eq '_data'
$title=$panel.Fields | Where-Object Name -eq '_title'
$rect=$panel.Fields | Where-Object Name -eq '_panel'
$rendered=$panel.Fields | Where-Object Name -eq '_rows'
foreach($ins in @(
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$data),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$title),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$rect),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,($panel.Methods | Where-Object Name -eq 'get_PanelWidth')),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,($panel.Methods | Where-Object Name -eq 'get_PanelFont')),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$reflow)
)){$il.InsertBefore($before,$ins)}
foreach($ret in @($layout.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Ret'})){
 $il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0))
 $il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$rect))
 $il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0))
 $il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$rendered))
 $il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$fit))
}
foreach($attr in $plugin.CustomAttributes){if($attr.AttributeType.Name -eq 'BepInPlugin'){$arg=$attr.ConstructorArguments[2];$attr.ConstructorArguments[2]=[Mono.Cecil.CustomAttributeArgument]::new($arg.Type,'0.4.3')}}
($plugin.Fields | Where-Object Name -eq 'Version').Constant='0.4.3'
$load=$plugin.Methods | Where-Object Name -eq 'Load'
foreach($i in $load.Body.Instructions){if($i.OpCode.Code -eq 'Ldstr' -and $i.Operand -like 'Status Panel 0.4.1 loaded*'){$i.Operand='Status Panel 0.4.3 loaded: Compact single panel with original icons, rich text and bounded scrolling.'}}
$a.Write($OutputDll);$a.Dispose();$h.Dispose()
'Built compact StatusPanel 0.4.3.'
