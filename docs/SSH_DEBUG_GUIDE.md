# SSH Port Mapping Guide

## Understanding the Mapping

This tool creates a **local port forward** to a remote SSH server.

### How It Works

```
Your Computer                    Remote Server
┌─────────────┐                 ┌──────────────┐
│             │                 │              │
│  SSH Client │───────────────→ │  SSH Server  │
│  localhost  │   Internet      │  Remote IP   │
│  Port 2222  │                 │  Port 22     │
│             │                 │              │
└─────────────┘                 └──────────────┘
       ↑
       │
    Mapping
```

### Example Configuration

**Scenario**: You want to SSH to a remote server at `192.168.1.100:22`

1. **Target IPv4 address**: `192.168.1.100`
2. **Target port**: `22`
3. **Local port**: `2222` (can be any available port)

After creating the mapping:

```bash
# Instead of:
ssh -p 22 user@192.168.1.100

# You can use:
ssh -p 2222 user@127.0.0.1
```

## netsh Command Explanation

The tool executes:
```cmd
netsh interface portproxy add v4tov4 ^
    listenport=2222 ^
    listenaddress=127.0.0.1 ^
    connectport=22 ^
    connectaddress=192.168.1.100
```

This means:
- **Listen** Windows listens on `127.0.0.1:2222` by default. Selecting **All interfaces** uses `0.0.0.0`.
- **Forward** Connections to that listener go to `192.168.1.100:22`.

## Common Issues & Solutions

### Issue 1: "Connection refused"

**Possible causes**:
1. Firewall blocking the local port
2. Remote server is not reachable
3. Wrong IP/port configuration

**Debug steps**:
```powershell
# Test if remote server is reachable
ping 192.168.1.100

# Test if remote SSH port is open
Test-NetConnection -ComputerName 192.168.1.100 -Port 22

# Check Windows Firewall
netsh advfirewall firewall show rule name=all | findstr 2222
```

### Issue 2: "Permission denied"

If Windows refuses to modify a rule, select **Restart as admin**. If SSH reports a login failure, check the remote username, key and account permissions. Elevating Port Mapper will not fix SSH authentication.

### Issue 3: SSH connection hangs

**Possible causes**:
1. Mapping not created correctly
2. Network routing issue
3. SSH server not responding

**Verify mapping**:
```powershell
# View all port mappings
netsh interface portproxy show all
```

Expected output:
```
Listen on ipv4:             Connect to ipv4:

Address         Port        Address         Port
--------------- ----------  --------------- ----------
127.0.0.1       2222        192.168.1.100   22
```

### Issue 4: Port already in use

**Error**: "Cannot create mapping"

**Solution**: Change local listen port to an unused port (e.g., 2223, 3333, etc.)

```powershell
# Check what's using a port
netstat -ano | findstr :2222
```

## Testing the Mapping

### Step 1: Create Mapping
1. Enter remote server IP
2. Enter remote SSH port
3. Enter local listen port
4. Click "Create"

### Step 2: Verify Mapping
```powershell
netsh interface portproxy show all
```

### Step 3: Test Connection
```bash
# Try to connect
ssh -v -p 2222 user@127.0.0.1
```

The `-v` flag shows verbose output for debugging.

### Step 4: Check Logs
- Open **Activity log** and look for errors at the time of the change.
- Compare the configured listener and target with the output of `netsh interface portproxy show v4tov4`.

## Advanced: Manual netsh Commands

### Create mapping manually
```cmd
netsh interface portproxy add v4tov4 listenport=2222 listenaddress=127.0.0.1 connectport=22 connectaddress=192.168.1.100
```

### Delete mapping manually
```cmd
netsh interface portproxy delete v4tov4 listenport=2222 listenaddress=127.0.0.1
```

### View all mappings
```cmd
netsh interface portproxy show all
```

## Firewall Configuration

For local-only access, test `127.0.0.1` directly. For access from another device, confirm that sharing the service is intended before checking the listener address and inbound firewall policy.

## SSH Client Configuration

You can add this to your `~/.ssh/config`:

```
Host myserver
    HostName 127.0.0.1
    Port 2222
    User yourusername
```

Then simply use:
```bash
ssh myserver
```

## Troubleshooting Checklist

- [ ] Running as Administrator?
- [ ] Remote server IP correct?
- [ ] Remote SSH port correct?
- [ ] Local port not in use?
- [ ] Mapping created successfully? (check with `netsh interface portproxy show all`)
- [ ] Firewall allows local port?
- [ ] Remote server reachable? (ping test)
- [ ] Remote SSH port open? (telnet or Test-NetConnection)

## Example Use Cases

### Case 1: Jump Server
```
Your PC → Port Forward → Jump Server → Final Destination
```

### Case 2: Multiple SSH Servers
```
localhost:2222 → Server1:22
localhost:2223 → Server2:22
localhost:2224 → Server3:22
```

### Case 3: Non-standard SSH Port
```
Remote SSH on port 2222:
localhost:22222 → RemoteServer:2222
```

## Need Help?

Check **Activity log** for errors and compare the selected rule with your SSH command. Redact private addresses and account names before sharing logs.
