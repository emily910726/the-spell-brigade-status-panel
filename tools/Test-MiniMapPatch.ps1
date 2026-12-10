param(
 [Parameter(Mandatory=$true)][string]$GameDirectory,
 [Parameter(Mandatory=$true)][string]$PluginDll,
 [string]$HelperDll
)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDirectory 'BepInEx\core\Mono.Cecil.dll')
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginDll)
function Check($condition,$label){if(!$condition){throw $label}}
function HasHook($method,$name){@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.FullName -eq 'MiniMapMarkers.MarkerEnhancements' -and $_.Operand.Name -eq $name}).Count -gt 0}
$module=$assembly.MainModule
$radar=$module.Types|Where-Object Name -eq Radar
$map=$module.Types|Where-Object Name -eq MapBehaviour
$plugin=$module.Types|Where-Object Name -eq Plugin
$refresh=$radar.Methods|Where-Object Name -eq Refresh
$draw=$map.Methods|Where-Object Name -eq Draw
$add=$radar.Methods|Where-Object Name -eq Add
Check (HasHook ($plugin.Methods|Where-Object Name -eq Load) Initialize) 'Helper must initialize with the plugin.'
Check ((HasHook $refresh BeginRefresh) -and (HasHook $refresh Enhance)) 'Every radar refresh must rebuild teammate and pickup markers.'
Check (HasHook $add Add) 'Deduplication must use target identity rather than distance.'
Check (HasHook $draw UseIcon) 'Native pickup sprites must be accepted by Draw.'
Check ((HasHook $draw DrawSelf) -and (HasHook $draw DrawFriend)) 'Self and teammate styling hooks must both exist.'
Check (@($draw.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldc_R4' -and $_.Operand -eq [single]2.25}).Count -eq 0) 'Nearby teammates must not be suppressed by the old distance check.'
foreach($method in @($refresh,$draw)){
 $ret=$method.Body.Instructions[$method.Body.Instructions.Count-1]
 Check (@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.Cil.Instruction] -and $_.Operand -eq $ret}).Count -eq 0) 'Return branches must not bypass enhancement hooks when objective text is disabled.'
}
$kind=$module.Types|Where-Object Name -eq Kind
Check (($kind.Fields|Where-Object Name -eq Experience).Constant -eq 10) 'Experience marker kind must not overlap existing kinds.'
$assembly.Dispose()
if(!$HelperDll){$HelperDll=Join-Path ([IO.Path]::GetDirectoryName((Resolve-Path -LiteralPath $PluginDll).Path)) 'MiniMap.Markers.dll'}
$helper=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($HelperDll)
$enhance=($helper.MainModule.Types|Where-Object Name -eq MarkerEnhancements).Methods|Where-Object Name -eq Enhance
Check (@($enhance.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'Clear' -and $_.Operand.DeclaringType.Name -like 'HashSet*'}).Count -gt 0) 'Player deduplication must be reset when pointer marks are replaced with identity marks.'
$helper.Dispose()
'PASS: MiniMap helper integration, native icon routing, nearby-player visibility and return branches.'
