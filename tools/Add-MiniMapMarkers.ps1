param(
 [Parameter(Mandatory=$true)][string]$GameDirectory,
 [Parameter(Mandatory=$true)][string]$InputDll,
 [Parameter(Mandatory=$true)][string]$HelperDll,
 [Parameter(Mandatory=$true)][string]$OutputDll
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GameDirectory).Path
Add-Type -Path "$game\BepInEx\core\Mono.Cecil.dll"
$prepared=Join-Path ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($OutputDll))) ('minimap-patchbase-'+[Guid]::NewGuid().ToString('N')+'.dll')
& (Join-Path $PSScriptRoot 'Prepare-MiniMapReference.ps1') -GameDirectory $game -InputDll $InputDll -OutputDll $prepared
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($prepared)
$h=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($HelperDll)
$mod=$a.MainModule
$helper=$h.MainModule.Types | Where-Object FullName -eq 'MiniMapMarkers.MarkerEnhancements'
function Helper($name){$mod.ImportReference(($helper.Methods|Where-Object Name -eq $name))}
function Ins($opcode,$operand){if($null -eq $operand){[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::$opcode)}else{[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::$opcode,$operand)}}
$radar=$mod.Types|Where-Object Name -eq Radar
$map=$mod.Types|Where-Object Name -eq MapBehaviour
$plugin=$mod.Types|Where-Object Name -eq Plugin
$mark=$mod.Types|Where-Object Name -eq Mark
$dot=$map.NestedTypes|Where-Object Name -eq Dot
$load=$plugin.Methods|Where-Object Name -eq Load
$config=($load.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'get_Config'}|Select-Object -First 1).Operand
$ret=$load.Body.Instructions[$load.Body.Instructions.Count-1]
$il=$load.Body.GetILProcessor()
foreach($i in @((Ins Ldsfld ($plugin.Fields|Where-Object Name -eq Logger)),(Ins Ldarg_0),(Ins Call $config),(Ins Call (Helper Initialize)))){$il.InsertBefore($ret,$i)}
$refresh=$radar.Methods|Where-Object Name -eq Refresh
$il=$refresh.Body.GetILProcessor()
$il.InsertBefore($refresh.Body.Instructions[0],(Ins Call (Helper BeginRefresh)))
$ret=$refresh.Body.Instructions[$refresh.Body.Instructions.Count-1]
$enhance=Ins Call (Helper Enhance)
$il.InsertBefore($ret,$enhance)
foreach($i in $refresh.Body.Instructions){if($i.Operand -is [Mono.Cecil.Cil.Instruction] -and $i.Operand -eq $ret){$i.Operand=$enhance}}
$add=$radar.Methods|Where-Object Name -eq Add
$add.Body.Instructions.Clear();$add.Body.ExceptionHandlers.Clear();$add.Body.Variables.Clear()
$il=$add.Body.GetILProcessor()
foreach($i in @((Ins Ldarg_0),(Ins Ldarg_1),(Ins Ldarg_2),(Ins Call (Helper Add)),(Ins Ret))){$il.Append($i)}
$style=$map.Methods|Where-Object Name -eq Style
$il=$style.Body.GetILProcessor()
foreach($ret in @($style.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ret'})){
 foreach($i in @((Ins Ldarg_0),(Ins Ldarg_1),(Ins Ldarg_2),(Ins Ldarg_3),(Ins Call (Helper Style)))){$il.InsertBefore($ret,$i)}
}
$draw=$map.Methods|Where-Object Name -eq Draw
$il=$draw.Body.GetILProcessor()
# Remove distance-based ally suppression; identity-based filtering now lives in the helper.
foreach($i in $draw.Body.Instructions|Where-Object {$_.Offset -ge 0x02ee -and $_.Offset -lt 0x0336}){$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop;$i.Operand=$null}
# Accept native pickup icons as well as objective and boss icons.
$start=$draw.Body.Instructions|Where-Object Offset -eq 0x0415
foreach($i in $draw.Body.Instructions|Where-Object {$_.Offset -ge 0x0415 -and $_.Offset -lt 0x044b}){$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop;$i.Operand=$null}
foreach($i in @((Ins Ldloc $draw.Body.Variables[12]),(Ins Ldloc $draw.Body.Variables[26]),(Ins Call (Helper UseIcon)))){$il.InsertBefore($start,$i)}
$before=$draw.Body.Instructions|Where-Object Offset -eq 0x0554
foreach($i in @((Ins Ldloc $draw.Body.Variables[23]),(Ins Ldfld ($dot.Fields|Where-Object Name -eq Img)),(Ins Ldloc $draw.Body.Variables[26]),(Ins Ldfld ($mark.Fields|Where-Object Name -eq Kind)),(Ins Call (Helper DrawFriend)))){$il.InsertBefore($before,$i)}
$ret=$draw.Body.Instructions[$draw.Body.Instructions.Count-1]
$self=$map.Fields|Where-Object Name -eq _self
$selfStart=Ins Ldarg_0
$il.InsertBefore($ret,$selfStart)
$il.InsertBefore($ret,(Ins Ldfld $self));$il.InsertBefore($ret,(Ins Ldfld ($dot.Fields|Where-Object Name -eq Img)))
foreach($field in @('Label','Rt')){
 $il.InsertBefore($ret,(Ins Ldarg_0));$il.InsertBefore($ret,(Ins Ldfld $self));$il.InsertBefore($ret,(Ins Ldfld ($dot.Fields|Where-Object Name -eq $field)))
}
$il.InsertBefore($ret,(Ins Call ($map.Methods|Where-Object Name -eq get_UiScale)))
$il.InsertBefore($ret,(Ins Call (Helper DrawSelf)))
foreach($i in $draw.Body.Instructions){if($i.Operand -is [Mono.Cecil.Cil.Instruction] -and $i.Operand -eq $ret){$i.Operand=$selfStart}}
# Widen short branches after adding hooks (Style has a switch shared with its return blocks).
foreach($type in $mod.Types){foreach($method in $type.Methods){if(!$method.HasBody){continue};foreach($i in $method.Body.Instructions){switch($i.OpCode.Code.ToString()){
 'Br_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Br} 'Brfalse_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Brfalse} 'Brtrue_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Brtrue}
 'Beq_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Beq} 'Bne_Un_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Bne_Un} 'Bge_Un_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Bge_Un}
 'Bge_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Bge} 'Blt_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Blt} 'Blt_Un_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Blt_Un}
 'Ble_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Ble} 'Ble_Un_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Ble_Un} 'Leave_S'{$i.OpCode=[Mono.Cecil.Cil.OpCodes]::Leave}
}}}}
foreach($attr in $plugin.CustomAttributes){if($attr.AttributeType.Name -eq 'BepInPlugin'){$arg=$attr.ConstructorArguments[2];$attr.ConstructorArguments[2]=[Mono.Cecil.CustomAttributeArgument]::new($arg.Type,'0.2.3')}}
($plugin.Fields|Where-Object Name -eq Version).Constant='0.2.3'
foreach($i in $load.Body.Instructions){if($i.OpCode.Code -eq 'Ldstr' -and $i.Operand -like '*0.2.2*'){$i.Operand=$i.Operand.Replace('0.2.2','0.2.3')}}
$a.Write($OutputDll);$a.Dispose();$h.Dispose()
Remove-Item -LiteralPath $prepared
'Built MiniMap 0.2.3.'
