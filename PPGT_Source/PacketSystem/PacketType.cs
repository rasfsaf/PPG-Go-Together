using System;

namespace PPGT.PacketSystem
{
	// Token: 0x02000039 RID: 57
	internal enum PacketType
	{
		// Token: 0x040000F7 RID: 247
		MemberInitialize,
		// Token: 0x040000F8 RID: 248
		MemberLoad,
		// Token: 0x040000F9 RID: 249
		Restart,
		// Token: 0x040000FA RID: 250
		Settings,
		// Token: 0x040000FB RID: 251
		GameSettings,
		// Token: 0x040000FC RID: 252
		Kick,
		// Token: 0x040000FD RID: 253
		SceneSwitch,
		// Token: 0x040000FE RID: 254
		SpawnObject,
		// Token: 0x040000FF RID: 255
		SpawnContraption,
		// Token: 0x04000100 RID: 256
		ContraptionData,
		// Token: 0x04000101 RID: 257
		ContraptionChunk,
		// Token: 0x04000102 RID: 258
		SpawnContraptionComplete,
		// Token: 0x04000103 RID: 259
		ShowContraptionOutline,
		// Token: 0x04000104 RID: 260
		HideContraptionOutline,
		// Token: 0x04000105 RID: 261
		RigidbodySync,
		// Token: 0x04000106 RID: 262
		TransformSync,
		// Token: 0x04000107 RID: 263
		TransformScaleSync,
		// Token: 0x04000108 RID: 264
		StartObjectDragging,
		// Token: 0x04000109 RID: 265
		StopObjectDragging,
		// Token: 0x0400010A RID: 266
		ObjectDelete,
		// Token: 0x0400010B RID: 267
		ObjectCreationUndo,
		// Token: 0x0400010C RID: 268
		ObjectPasteUndo,
		// Token: 0x0400010D RID: 269
		ObjectUse,
		// Token: 0x0400010E RID: 270
		ObjectUseContinuousStart,
		// Token: 0x0400010F RID: 271
		ObjectUseContinuousStop,
		// Token: 0x04000110 RID: 272
		ObjectFreeze,
		// Token: 0x04000111 RID: 273
		ObjectUnfreeze,
		// Token: 0x04000112 RID: 274
		ObjectWeightless,
		// Token: 0x04000113 RID: 275
		ObjectWeightful,
		// Token: 0x04000114 RID: 276
		ObjectToggleCollision,
		// Token: 0x04000115 RID: 277
		ObjectGripAttach,
		// Token: 0x04000116 RID: 278
		ObjectGripDrop,
		// Token: 0x04000117 RID: 279
		ObjectRotation,
		// Token: 0x04000118 RID: 280
		ObjectPhysProperties,
		// Token: 0x04000119 RID: 281
		ObjectTemperature,
		// Token: 0x0400011A RID: 282
		ObjectIgnite,
		// Token: 0x0400011B RID: 283
		ObjectIgniteAt,
		// Token: 0x0400011C RID: 284
		ObjectIgniteAction,
		ObjectExtinguish,
		// Token: 0x0400011D RID: 285
		ClearEverything,
		// Token: 0x0400011E RID: 286
		ClearDebris,
		// Token: 0x0400011F RID: 287
		PersonScale,
		// Token: 0x04000120 RID: 288
		PersonPose,
		// Token: 0x04000121 RID: 289
		SetSprite,
		// Token: 0x04000122 RID: 290
		DestroyableBreak,
		// Token: 0x04000123 RID: 291
		ExplosiveExplode,
		// Token: 0x04000124 RID: 292
		BombExplode,
		// Token: 0x04000125 RID: 293
		ExplosiveArmed,
		// Token: 0x04000126 RID: 294
		JointBreak,
		// Token: 0x04000127 RID: 295
		Stabbed,
		// Token: 0x04000128 RID: 296
		UnStabbed,
		// Token: 0x04000129 RID: 297
		Stabbing,
		// Token: 0x0400012A RID: 298
		PowerSpawn,
		// Token: 0x0400012B RID: 299
		PowerPosition,
		// Token: 0x0400012C RID: 300
		PowerDestroy,
		// Token: 0x0400012D RID: 301
		CreateDistanceWire,
		// Token: 0x0400012E RID: 302
		CreateFixedWire,
		// Token: 0x0400012F RID: 303
		CreateSpringWire,
		// Token: 0x04000130 RID: 304
		CreatePin,
		// Token: 0x04000131 RID: 305
		CreateSerpentineBelt,
		// Token: 0x04000132 RID: 306
		CreateLink,
		// Token: 0x04000133 RID: 307
		HoverDestroy,
		// Token: 0x04000134 RID: 308
		LimbSync,
		// Token: 0x04000135 RID: 309
		LimbBone,
		// Token: 0x04000136 RID: 310
		LimbCrush,
		// Token: 0x04000137 RID: 311
		PersonSync,
		// Token: 0x04000138 RID: 312
		SkinDamage,
		// Token: 0x04000139 RID: 313
		BleedingParticle,
		// Token: 0x0400013A RID: 314
		MachineryDestroy,
		// Token: 0x0400013B RID: 315
		EnvironmentalSettings,
		// Token: 0x0400013C RID: 316
		SlowmotionToggle,
		// Token: 0x0400013D RID: 317
		PauseToggle,
		// Token: 0x0400013E RID: 318
		ObjectFields,
		// Token: 0x0400013F RID: 319
		CursorPosition,
		CreateSliderWire = 75,
		ObjectEmpHit = 76
	}
}
