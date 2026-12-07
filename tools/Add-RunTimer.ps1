<#
.SYNOPSIS
Adds the run timer to an unmodified StatusPanel 0.4.0 DLL.
.EXAMPLE
pwsh ./tools/Add-RunTimer.ps1 -GameDirectory 'D:\SteamLibrary\steamapps\common\The Spell Brigade' -OriginalDll 'D:\Downloads\StatusPanel.dll' -OutputDll './StatusPanel-timer.dll'
#>
param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [Parameter(Mandatory=$true)][string]$OriginalDll,
    [Parameter(Mandatory=$true)][string]$OutputDll
)
$ErrorActionPreference='Stop'
$gameDir=(Resolve-Path -LiteralPath $GameDirectory).Path
$source=(Resolve-Path -LiteralPath $OriginalDll).Path
$outputPath=[IO.Path]::GetFullPath($OutputDll)
if($source -eq $outputPath){throw 'Use a separate output file; do not overwrite the original.'}
if((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -ne '4A2E9B932D870398D7BF1421F9AA11B36762101E8AC790303961640192C4D378'){throw 'Expected unmodified StatusPanel 0.4.0. Do not patch an already patched DLL.'}
Add-Type -Path "$gameDir\BepInEx\core\Mono.Cecil.dll"
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($source)
$g=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$gameDir\BepInEx\interop\Runtime.dll")
$mod=$a.MainModule
$snap=$mod.Types | Where-Object FullName -eq 'StatusPanel.Snapshot'
$row=$mod.Types | Where-Object FullName -eq 'StatusPanel.RowData'
$run=$g.MainModule.Types | Where-Object Name -eq 'RunManager'
$single=$g.MainModule.Types | Where-Object Name -eq 'NetworkSingleton`1'
$getter=$single.Methods | Where-Object Name -eq 'get_Instance'
$instance=[Mono.Cecil.MethodReference]::new('get_Instance',$getter.ReturnType,$mod.ImportReference($run.BaseType))
$instance.HasThis=$false
$getTime=$mod.ImportReference(($run.Methods | Where-Object Name -eq 'GetCurrentRunTimeInSeconds'))
$helper=[Mono.Cecil.MethodDefinition]::new('GetRunTimeLabel',[Mono.Cecil.MethodAttributes]::Private -bor [Mono.Cecil.MethodAttributes]::Static,$mod.TypeSystem.String)
$snap.Methods.Add($helper)
$helper.Body.InitLocals=$true
$runVar=[Mono.Cecil.Cil.VariableDefinition]::new($mod.ImportReference($run))
$secsVar=[Mono.Cecil.Cil.VariableDefinition]::new($mod.TypeSystem.Int32)
$labelVar=[Mono.Cecil.Cil.VariableDefinition]::new($mod.TypeSystem.String)
$helper.Body.Variables.Add($runVar); $helper.Body.Variables.Add($secsVar); $helper.Body.Variables.Add($labelVar)
$il=$helper.Body.GetILProcessor()
function Emit($op,$operand){if($null -eq $operand){$il.Append([Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::$op))}else{$il.Append([Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::$op,$operand))}}
$fallback=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr,'<color=#ffd866>本局时间  --:--</color>')
$done=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldloc,$labelVar)
$missing=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr,'<color=#ffd866>本局时间  --:--</color>')
$allInstructions=@($mod.Types | ForEach-Object {$_.Methods} | Where-Object HasBody | ForEach-Object {$_.Body.Instructions})
$neq=($allInstructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.FullName -eq 'System.Boolean UnityEngine.Object::op_Inequality(UnityEngine.Object,UnityEngine.Object)'} | Select-Object -First 1).Operand
$format=[Mono.Cecil.MethodReference]::new('Format',$mod.TypeSystem.String,$mod.TypeSystem.String)
$format.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($mod.TypeSystem.String))
$format.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($mod.TypeSystem.Object))
$format.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($mod.TypeSystem.Object))
Emit 'Call' $instance
$start=$helper.Body.Instructions[0]
Emit 'Stloc' $runVar
Emit 'Ldloc' $runVar
Emit 'Ldnull'
Emit 'Call' $neq
Emit 'Brfalse' $missing
Emit 'Ldloc' $runVar
Emit 'Callvirt' $getTime
Emit 'Conv_I4'
Emit 'Stloc' $secsVar
Emit 'Ldloc' $secsVar
Emit 'Ldc_I4_0'
$nonnegative=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr,'<color=#ffd866>本局时间  {0:00}:{1:00}</color>')
Emit 'Bge' $nonnegative
Emit 'Ldc_I4_0'
Emit 'Stloc' $secsVar
$il.Append($nonnegative)
Emit 'Ldloc' $secsVar
Emit 'Ldc_I4' ([int]60)
Emit 'Div'
Emit 'Box' $mod.TypeSystem.Int32
Emit 'Ldloc' $secsVar
Emit 'Ldc_I4' ([int]60)
Emit 'Rem'
Emit 'Box' $mod.TypeSystem.Int32
Emit 'Call' $format
Emit 'Stloc' $labelVar
Emit 'Leave' $done
$il.Append($missing)
Emit 'Stloc' $labelVar
Emit 'Leave' $done
# Report timer failures once using the existing plugin logger; keep other rows working.
$exceptionType=($snap.Methods | Where-Object Name -eq 'Report').Parameters[1].ParameterType
$exceptionVar=[Mono.Cecil.Cil.VariableDefinition]::new($exceptionType)
$helper.Body.Variables.Add($exceptionVar)
$catch=[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Stloc,$exceptionVar)
$il.Append($catch)
Emit 'Ldstr' 'RunTime'
Emit 'Ldloc' $exceptionVar
Emit 'Call' ($snap.Methods | Where-Object Name -eq 'Report')
Emit 'Leave' $fallback
$il.Append($fallback)
Emit 'Stloc' $labelVar
Emit 'Br' $done
$il.Append($done)
Emit 'Ret'
$eh=[Mono.Cecil.Cil.ExceptionHandler]::new([Mono.Cecil.Cil.ExceptionHandlerType]::Catch)
$eh.CatchType=$exceptionType; $eh.TryStart=$start; $eh.TryEnd=$catch; $eh.HandlerStart=$catch; $eh.HandlerEnd=$fallback
$helper.Body.ExceptionHandlers.Add($eh)

# The final Build return already has the rows on its stack. Insert at index zero.
$build=$snap.Methods | Where-Object Name -eq 'Build'
$ret=$build.Body.Instructions[$build.Body.Instructions.Count-1]
if($ret.OpCode.Code -ne 'Ret'){throw 'Unexpected Build method'}
$rowsType=$build.Body.Instructions[$build.Body.Instructions.Count-2].Operand.FieldType
$insert=[Mono.Cecil.MethodReference]::new('Insert',$mod.TypeSystem.Void,$rowsType)
$insert.HasThis=$true
$insert.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($mod.TypeSystem.Int32))
$listAdd=($build.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'Add'} | Select-Object -First 1).Operand
$insert.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($listAdd.Parameters[0].ParameterType))
$rowCtor=$row.Methods | Where-Object Name -eq '.ctor'
$text=$row.Fields | Where-Object Name -eq 'Text'
$bi=$build.Body.GetILProcessor()
$new=@(
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Newobj,$rowCtor),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$helper),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Stfld,$text),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Callvirt,$insert)
)
foreach($i in $new){$bi.InsertBefore($ret,$i)}
$a.Write($outputPath)
$a.Dispose(); $g.Dispose()
Write-Output 'Patched DLL written.'
