// --------------------------------------------------------------------------
// Gurux Ltd
//
// Copyright (c) Gurux Ltd.
//
// This file is part of Gurux Device Framework.
//
// Commit: $Format:%H$
// Date:   $Format:%cI$
//
// This software is available under either of the following licenses:
//
// 1. GNU General Public License, version 2 only (GPL-2.0-only).
//    See the LICENSE file included with this distribution.
//
// 2. A commercial license granted by Gurux Ltd under a separate written
//    agreement. Use under this option requires a valid commercial license
//    and is governed by the terms of that agreement.
//
// If you have not obtained a commercial license from Gurux Ltd,
// use of this software is governed by GPL-2.0-only.
//
// Commercial licensing: https://www.gurux.fi/
//
// SPDX-License-Identifier: GPL-2.0-only OR LicenseRef-Gurux-Commercial
// --------------------------------------------------------------------------

using System.Diagnostics;

namespace Gurux.Common
{
    /// <summary>Links application cancellation to every transport operation, including readout helpers without token parameters.</summary>
    /// <param name="inner">Caller-owned transport to receive forwarded operations.</param>
    /// <param name="applicationToken">Token that cancels communication when the application is interrupted.</param>
    /// <exception cref="ArgumentNullException">The wrapped transport is null.</exception>
    /// <remarks>Wrapping the transport does not transfer ownership of its resources.</remarks>
    public sealed class GXCancellationMedia(IGXAsyncMedia inner, CancellationToken applicationToken) : IGXAsyncMedia
    {
        /// <summary>Transport receiving forwarded operations and retaining ownership of its resources.</summary>
        private readonly IGXAsyncMedia _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        /// <summary>Application lifetime token linked to transport opens, sends and receives.</summary>
        private readonly CancellationToken _applicationToken = applicationToken;

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public async Task OpenAsync(CancellationToken cancellationToken = default)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_applicationToken, cancellationToken);
            linked.Token.ThrowIfCancellationRequested();
            if (_inner.IsOpen)
            {
                return;
            }

            try
            {
                await _inner.OpenAsync(linked.Token).ConfigureAwait(false);
            }
            catch
            {
                // Preserve the open/cancellation failure if transport cleanup also fails.
                try
                {
                    await _inner.CloseAsync().ConfigureAwait(false);
                }
                catch (Exception)
                {
                }

                throw;
            }
        }

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public async Task<bool> ReceiveAsync<T>(ReceiveParameters<T> args, CancellationToken cancellationToken = default)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_applicationToken, cancellationToken);
            linked.Token.ThrowIfCancellationRequested();
            return await _inner.ReceiveAsync(args, linked.Token).ConfigureAwait(false);
        }

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public async ValueTask SendAsync(ReadOnlyMemory<byte> data, string? receiver = null, CancellationToken cancellationToken = default)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_applicationToken, cancellationToken);
            linked.Token.ThrowIfCancellationRequested();
            await _inner.SendAsync(data, receiver, linked.Token).ConfigureAwait(false);
        }

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public void Open() => OpenAsync().GetAwaiter().GetResult();

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public bool Receive<T>(ReceiveParameters<T> args) => ReceiveAsync(args).GetAwaiter().GetResult();

        /// <inheritdoc/>
        /// <remarks>Application cancellation is observed in addition to any operation cancellation token.</remarks>
        public void Send(object data, string receiver)
        {
            _applicationToken.ThrowIfCancellationRequested();
            _inner.Send(data, receiver);
        }

        // Closing must remain possible after application cancellation.

        /// <inheritdoc/>
        public Task CloseAsync() => _inner.CloseAsync();

        /// <inheritdoc/>
        public void Close() => _inner.Close();

        /// <inheritdoc/>
        public IDisposable BeginSynchronous() => _inner.BeginSynchronous();

        /// <inheritdoc/>
        public event EventHandler<ReceiveEventArgs>? OnReceived { add => _inner.OnReceived += value; remove => _inner.OnReceived -= value; }

        /// <inheritdoc/>
        public event EventHandler<MediaErrorEventArgs>? OnError { add => _inner.OnError += value; remove => _inner.OnError -= value; }

        /// <inheritdoc/>
        public event EventHandler<MediaStateEventArgs>? OnMediaStateChange { add => _inner.OnMediaStateChange += value; remove => _inner.OnMediaStateChange -= value; }

        /// <inheritdoc/>
        public event EventHandler<TraceEventArgs>? OnTrace { add => _inner.OnTrace += value; remove => _inner.OnTrace -= value; }

        /// <inheritdoc/>
        public void Copy(object target) => _inner.Copy(target);

        /// <inheritdoc/>
        public string Name => _inner.Name;

        /// <inheritdoc/>
        public TraceLevel Trace { get => _inner.Trace; set => _inner.Trace = value; }

        /// <inheritdoc/>
        public bool IsOpen => _inner.IsOpen;

        /// <inheritdoc/>
        public bool Properties(IGXWindow? parent = null) => _inner.Properties(parent);

        /// <inheritdoc/>
        public Task<bool> PropertiesAsync(IGXWindow? parent = null, CancellationToken cancellationToken = default) => _inner.PropertiesAsync(parent, cancellationToken);

        /// <inheritdoc/>
        public IGXWindow? PropertiesForm => _inner.PropertiesForm;

        /// <inheritdoc/>
        public string MediaType => _inner.MediaType;

        /// <inheritdoc/>
        public bool Enabled => _inner.Enabled;

        /// <inheritdoc/>
        public string? Settings { get => _inner.Settings; set => _inner.Settings = value; }

        /// <inheritdoc/>
        public string? JsonSettings { get => _inner.JsonSettings; set => _inner.JsonSettings = value; }

        /// <inheritdoc/>
        public object? Synchronous => _inner.Synchronous;

        /// <inheritdoc/>
        public bool IsSynchronous => _inner.IsSynchronous;

        /// <inheritdoc/>
        public void ResetSynchronousBuffer() => _inner.ResetSynchronousBuffer();

        /// <inheritdoc/>
        public ulong BytesSent => _inner.BytesSent;

        /// <inheritdoc/>
        public ulong BytesReceived => _inner.BytesReceived;

        /// <inheritdoc/>
        public void ResetByteCounters() => _inner.ResetByteCounters();

        /// <inheritdoc/>
        public IReadOnlyList<GXValidationError> Validate() => _inner.Validate();

        /// <inheritdoc/>
        public object? Eop { get => _inner.Eop; set => _inner.Eop = value; }

        /// <inheritdoc/>
        public int ConfigurableSettings { get => _inner.ConfigurableSettings; set => _inner.ConfigurableSettings = value; }

        /// <inheritdoc/>
        public object SyncRoot => _inner.SyncRoot;
    }
}
