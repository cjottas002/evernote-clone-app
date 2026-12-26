using System;

namespace EvernoteClone.Services.Exceptions;

/// <summary>Fallo de un servicio externo con un mensaje que se puede mostrar al usuario.</summary>
public class ServiceException(string message, Exception? innerException = null) : Exception(message, innerException);
