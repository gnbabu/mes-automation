$Server=$args[0]
$Database=$args[1]
$RepoPath=$args[2]
$Operation=$args[3]

$TimerWatch = [System.Diagnostics.Stopwatch]::StartNew()
$ErrorLogFilePath = "$RepoPath\99_ErrorLog.txt"
$OHDeployScript = "$RepoPath\OHDeployScript.txt"

if(Test-Path "$ErrorLogFilePath")
{
	Clear-Content -Path "$ErrorLogFilePath"
}

if(Test-Path "$OHDeployScript")
{
	Clear-Content -Path "$OHDeployScript"
}

$ExecDirectoryArry =  @('')
$ExecFileListArry = @('')

try 
{
	if ($Operation -eq "AdHoc") 
	{
		Write-Output "The variables are equal."
	} 
	else 
	{
		for ($i = 0; $i -lt $ExecDirectoryArry.Length; $i++) 
		{
			$sourceDirectory = "$RepoPath\"+$ExecDirectoryArry[$i]+"\"
			$sourceFileList = "$RepoPath\"+$ExecFileListArry[$i]
			$fileCreateList = Get-Content -Path "$sourceFileList"

			foreach ($fileProcess in $fileCreateList) 
			{
				try 
				{
					if(!(Test-Path "$sourceDirectory$fileProcess"))
					{
						$exception = "$fileProcess doesn't exist in $sourceDirectory$fileProcess"
						Out-File -FilePath "$ErrorLogFilePath" -Append -InputObject $exception -Encoding UTF8
					}
					else
					{
						Out-File -FilePath "$OHDeployScript" -Append -InputObject "PRINT 'Executing file $fileProcess'" -Encoding UTF8
						Out-File -FilePath "$OHDeployScript" -Append -InputObject "GO" -Encoding UTF8
						Out-File -FilePath "$OHDeployScript" -Append -InputObject ":r ${sourceDirectory}${fileProcess}" -Encoding UTF8
						Out-File -FilePath "$OHDeployScript" -Append -InputObject "GO" -Encoding UTF8
					}
				}
				catch 
				{
					Write-Error "Failed to execute file ${fileProcess}: $($_.Exception.Message)"
					$exception = "Failed to execute file ${fileProcess}: $($_.Exception.Message)"
					Out-File -FilePath "$ErrorLogFilePath" -Append -InputObject $exception -Encoding UTF8
				}
			}
		}
	}
}
catch 
{
	$exception = "Failed to execute file ${fileProcess}: $($_.Exception.Message)"
	Out-File -FilePath "$ErrorLogFilePath" -Append -InputObject $exception -Encoding UTF8
}

if(Test-Path "$OHDeployScript")
{
	& sqlcmd -S "$Server" -d "$Database" -i "$OHDeployScript"
}
else
{
	$exception = "Failed to execute file ${OHDeployScript}: $($_.Exception.Message)"
	Out-File -FilePath "$ErrorLogFilePath" -Append -InputObject $exception -Encoding UTF8
}

$TimerWatch.Stop()

Write-Host "Elasped Time: " + $TimerWatch.Elapsed
