using System;
using System.Collections.Generic;
using System.Text;
using PPGT.Protocol;
using UnityEngine;

namespace PPGT.PacketSystem
{
	// Token: 0x02000034 RID: 52
	internal class Packet : IDisposable
	{
		// Token: 0x17000035 RID: 53
		// (get) Token: 0x060001D6 RID: 470 RVA: 0x0000A9BA File Offset: 0x00008BBA
		internal int Length
		{
			get
			{
				return this.m_Buffer.Count;
			}
		}

		// Token: 0x17000036 RID: 54
		// (get) Token: 0x060001D7 RID: 471 RVA: 0x0000A9C7 File Offset: 0x00008BC7
		internal int UnreadLength
		{
			get
			{
				return this.Length - this.m_ReadPos;
			}
		}

		// Token: 0x060001D8 RID: 472 RVA: 0x0000A9D6 File Offset: 0x00008BD6
		internal void WriteLength()
		{
			this.m_Buffer.InsertRange(0, BitConverter.GetBytes(this.m_Buffer.Count));
		}

		// Token: 0x060001D9 RID: 473 RVA: 0x0000A9F4 File Offset: 0x00008BF4
		internal void InsertInt(int value)
		{
			this.m_Buffer.InsertRange(0, BitConverter.GetBytes(value));
		}

		// Token: 0x060001DA RID: 474 RVA: 0x0000AA08 File Offset: 0x00008C08
		internal byte[] ToArray()
		{
			this.m_ReadableBuffer = this.m_Buffer.ToArray();
			return this.m_ReadableBuffer;
		}

		// Token: 0x060001DB RID: 475 RVA: 0x0000AA21 File Offset: 0x00008C21
		internal void Reset(bool shouldReset = true)
		{
			if (shouldReset)
			{
				this.m_Buffer.Clear();
				this.m_ReadableBuffer = null;
				this.m_ReadPos = 0;
				return;
			}
			this.m_ReadPos -= 4;
		}

		// Token: 0x060001DC RID: 476 RVA: 0x0000AA4E File Offset: 0x00008C4E
		internal void SetBytes(byte[] data)
		{
			this.Write(data);
			this.m_ReadableBuffer = this.m_Buffer.ToArray();
		}

		// Token: 0x060001DD RID: 477 RVA: 0x0000AA68 File Offset: 0x00008C68
		internal byte[] GetBytes()
		{
			return this.m_Buffer.ToArray();
		}

		// Token: 0x060001DE RID: 478 RVA: 0x0000AA75 File Offset: 0x00008C75
		internal Packet(PacketType type)
		{
			this.m_Buffer = new List<byte>();
			this.m_ReadPos = 0;
			this.Write((int)type);
			this.Type = type;
		}

		// Token: 0x060001DF RID: 479 RVA: 0x0000AA9D File Offset: 0x00008C9D
		internal Packet(byte[] data)
		{
			this.m_Buffer = new List<byte>();
			this.m_ReadPos = 0;
			this.SetBytes(data);
			this.Type = (PacketType)this.ReadInt();
		}

		// Token: 0x060001E0 RID: 480 RVA: 0x0000AACA File Offset: 0x00008CCA
		internal void Write(byte value)
		{
			this.m_Buffer.Add(value);
		}

		// Token: 0x060001E1 RID: 481 RVA: 0x0000AAD8 File Offset: 0x00008CD8
		internal void Write(byte[] value)
		{
			this.m_Buffer.AddRange(value);
		}

		// Token: 0x060001E2 RID: 482 RVA: 0x0000AAE6 File Offset: 0x00008CE6
		internal void Write(short value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E3 RID: 483 RVA: 0x0000AAF9 File Offset: 0x00008CF9
		internal void Write(ushort value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E4 RID: 484 RVA: 0x0000AB0C File Offset: 0x00008D0C
		internal void Write(ulong value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E5 RID: 485 RVA: 0x0000AB1F File Offset: 0x00008D1F
		internal void Write(int value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E6 RID: 486 RVA: 0x0000AB32 File Offset: 0x00008D32
		internal void Write(uint value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E7 RID: 487 RVA: 0x0000AB45 File Offset: 0x00008D45
		internal void Write(long value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E8 RID: 488 RVA: 0x0000AB58 File Offset: 0x00008D58
		internal void Write(float value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001E9 RID: 489 RVA: 0x0000AB6B File Offset: 0x00008D6B
		internal void Write(bool value)
		{
			this.m_Buffer.AddRange(BitConverter.GetBytes(value));
		}

		// Token: 0x060001EA RID: 490 RVA: 0x0000AB7E File Offset: 0x00008D7E
		internal void Write(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				this.Write(0);
				return;
			}
			byte[] bytes = Encoding.UTF8.GetBytes(value);
			this.Write(bytes.Length);
			this.m_Buffer.AddRange(bytes);
		}

		// Token: 0x060001EB RID: 491 RVA: 0x0000ABA2 File Offset: 0x00008DA2
		internal void Write(Vector3 value)
		{
			this.Write(value.x);
			this.Write(value.y);
			this.Write(value.z);
		}

		// Token: 0x060001EC RID: 492 RVA: 0x0000ABC8 File Offset: 0x00008DC8
		internal void Write(Vector2 value)
		{
			this.Write(value.x);
			this.Write(value.y);
		}

		// Token: 0x060001ED RID: 493 RVA: 0x0000ABE2 File Offset: 0x00008DE2
		internal void Write(Quaternion value)
		{
			this.Write(value.x);
			this.Write(value.y);
			this.Write(value.z);
			this.Write(value.w);
		}

		// Token: 0x060001EE RID: 494 RVA: 0x0000AC14 File Offset: 0x00008E14
		internal void Write(Color32 value)
		{
			this.Write(value.r);
			this.Write(value.g);
			this.Write(value.b);
			this.Write(value.a);
		}

		// Token: 0x060001EF RID: 495 RVA: 0x0000AC46 File Offset: 0x00008E46
		internal void Write(Color value)
		{
			this.Write(value.r);
			this.Write(value.g);
			this.Write(value.b);
			this.Write(value.a);
		}

		// Token: 0x060001F0 RID: 496 RVA: 0x0000AC78 File Offset: 0x00008E78
		internal void WritePlayerId(uint playerId)
		{
			this.Write(playerId);
		}

		// Token: 0x060001F1 RID: 497 RVA: 0x0000AC88 File Offset: 0x00008E88
		internal void Write(Guid value)
		{
			byte[] array = value.ToByteArray();
			this.Write(array.Length);
			this.Write(array);
		}

		// Token: 0x060001F2 RID: 498 RVA: 0x0000ACAD File Offset: 0x00008EAD
		internal byte ReadByte()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				byte b = this.m_ReadableBuffer[this.m_ReadPos];
				this.m_ReadPos++;
				return b;
			}
			throw new Exception("Failed to read byte value.");
		}

		// Token: 0x060001F3 RID: 499 RVA: 0x0000ACE8 File Offset: 0x00008EE8
		internal byte[] ReadBytes(int length)
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				byte[] array = this.m_Buffer.GetRange(this.m_ReadPos, length).ToArray();
				this.m_ReadPos += length;
				return array;
			}
			throw new Exception("Failed to read byte[] value.");
		}

		// Token: 0x060001F4 RID: 500 RVA: 0x0000AD38 File Offset: 0x00008F38
		internal short ReadShort()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				short num = BitConverter.ToInt16(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 2;
				return num;
			}
			throw new Exception("Failed to read short value.");
		}

		// Token: 0x060001F5 RID: 501 RVA: 0x0000AD77 File Offset: 0x00008F77
		internal ushort ReadUShort()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				ushort num = BitConverter.ToUInt16(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 2;
				return num;
			}
			throw new Exception("Failed to read ushort value.");
		}

		// Token: 0x060001F6 RID: 502 RVA: 0x0000ADB6 File Offset: 0x00008FB6
		internal ulong ReadULong()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				ulong num = BitConverter.ToUInt64(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 8;
				return num;
			}
			throw new Exception("Failed to read ulong value.");
		}

		// Token: 0x060001F7 RID: 503 RVA: 0x0000ADF5 File Offset: 0x00008FF5
		internal int ReadInt()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				int num = BitConverter.ToInt32(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 4;
				return num;
			}
			throw new Exception("Failed to read int value.");
		}

		// Token: 0x060001F8 RID: 504 RVA: 0x0000AE34 File Offset: 0x00009034
		internal uint ReadUInt()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				uint num = BitConverter.ToUInt32(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 4;
				return num;
			}
			throw new Exception("Failed to read uint value.");
		}

		// Token: 0x060001F9 RID: 505 RVA: 0x0000AE73 File Offset: 0x00009073
		internal long ReadLong()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				long num = BitConverter.ToInt64(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 8;
				return num;
			}
			throw new Exception("Failed to read long value.");
		}

		// Token: 0x060001FA RID: 506 RVA: 0x0000AEB2 File Offset: 0x000090B2
		internal float ReadFloat()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				float num = BitConverter.ToSingle(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos += 4;
				return num;
			}
			throw new Exception("Failed to read float value.");
		}

		// Token: 0x060001FB RID: 507 RVA: 0x0000AEF1 File Offset: 0x000090F1
		internal bool ReadBool()
		{
			if (this.m_Buffer.Count > this.m_ReadPos)
			{
				bool flag = BitConverter.ToBoolean(this.m_ReadableBuffer, this.m_ReadPos);
				this.m_ReadPos++;
				return flag;
			}
			throw new Exception("Failed to read bool value.");
		}

		// Token: 0x060001FC RID: 508 RVA: 0x0000AF30 File Offset: 0x00009130
		internal string ReadString()
		{
			string text;
			try
			{
				int num = this.ReadInt();
				if (num <= 0)
				{
					return string.Empty;
				}
				string @string = Encoding.UTF8.GetString(this.m_ReadableBuffer, this.m_ReadPos, num);
				this.m_ReadPos += num;
				text = @string;
			}
			catch
			{
				throw new Exception("Failed to read string value.");
			}
			return text;
		}

		// Token: 0x060001FD RID: 509 RVA: 0x0000AF94 File Offset: 0x00009194
		internal Vector3 ReadVector3()
		{
			return new Vector3(this.ReadFloat(), this.ReadFloat(), this.ReadFloat());
		}

		// Token: 0x060001FE RID: 510 RVA: 0x0000AFAD File Offset: 0x000091AD
		internal Vector2 ReadVector2()
		{
			return new Vector2(this.ReadFloat(), this.ReadFloat());
		}

		// Token: 0x060001FF RID: 511 RVA: 0x0000AFC0 File Offset: 0x000091C0
		internal Quaternion ReadQuaternion()
		{
			return new Quaternion(this.ReadFloat(), this.ReadFloat(), this.ReadFloat(), this.ReadFloat());
		}

		// Token: 0x06000200 RID: 512 RVA: 0x0000AFE0 File Offset: 0x000091E0
		internal Color32 ReadColor32()
		{
			Color32 color = default(Color32);
			color.r = this.ReadByte();
			color.g = this.ReadByte();
			color.b = this.ReadByte();
			color.a = this.ReadByte();
			return color;
		}

		// Token: 0x06000201 RID: 513 RVA: 0x0000B02A File Offset: 0x0000922A
		internal Color ReadColor()
		{
			return new Color(this.ReadFloat(), this.ReadFloat(), this.ReadFloat(), this.ReadFloat());
		}

		// Token: 0x06000202 RID: 514 RVA: 0x0000B049 File Offset: 0x00009249
		internal uint ReadPlayerId()
		{
			return this.ReadUInt();
		}

		// Token: 0x06000203 RID: 515 RVA: 0x0000B056 File Offset: 0x00009256
		internal Guid ReadGuid()
		{
			return new Guid(this.ReadBytes(this.ReadInt()));
		}

		// Token: 0x06000204 RID: 516 RVA: 0x0000B069 File Offset: 0x00009269
		protected virtual void Dispose(bool disposing)
		{
			if (!this.m_Disposed)
			{
				if (disposing)
				{
					this.m_Buffer = null;
					this.m_ReadableBuffer = null;
					this.m_ReadPos = 0;
				}
				this.m_Disposed = true;
			}
		}

		// Token: 0x06000205 RID: 517 RVA: 0x0000B092 File Offset: 0x00009292
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		// Token: 0x040000EB RID: 235
		internal readonly PacketType Type;

		// Token: 0x040000EC RID: 236
		private List<byte> m_Buffer;

		// Token: 0x040000ED RID: 237
		private byte[] m_ReadableBuffer;

		// Token: 0x040000EE RID: 238
		private int m_ReadPos;

		// Token: 0x040000EF RID: 239
		private bool m_Disposed;
	}
}
